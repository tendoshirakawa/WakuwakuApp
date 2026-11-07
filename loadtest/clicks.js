// Load test for the click API, with k6.
// Run: k6 run -e SCENARIO=average loadtest/clicks.js   (or SCENARIO=peak)
// The app must be running at BASE_URL (default http://localhost:5152). See loadtest/README.md.

import http from "k6/http";
import { check } from "k6";
import { Trend, Counter } from "k6/metrics";
import { WebSocket } from "k6/websockets";
import { setInterval, setTimeout, clearInterval, clearTimeout } from "k6/timers";

const BASE_URL = __ENV.BASE_URL || "http://localhost:5152";
const SCENARIO = __ENV.SCENARIO || "average";

// 学習メモ: シナリオは 06_Testing/test-plan.md の条件(仮)に合わせている。
// constant-arrival-rate は「毎秒何回送るか」を決める方式。空いている VU がある間は、サーバーが遅くなっても送る回数は減らないので、実際の人の押し方に近い。
// VU が全員応答待ちになると送れなかった分は dropped_iterations として数えられる。結果を見るときはこの数も確かめる。
// 仮想ユーザー(VU)の数を決める方式だと、応答が遅いほど送る回数が黙って減り、遅さが隠れてしまう。
const PLANS = {
  average: { rate: 9, duration: "10m", vus: 30 },
  peak: { rate: 300, duration: "3m", vus: 400 }
};
const plan = PLANS[SCENARIO];
if (!plan) {
  throw new Error(`Unknown SCENARIO: ${SCENARIO}. Use average or peak.`);
}
// DURATION is for a shorter run, for example -e DURATION=30s. Only whole seconds or minutes are supported.
if (__ENV.DURATION) {
  plan.duration = __ENV.DURATION;
}
// RATE is for finding the limit, for example -e RATE=2000. More VUs are prepared so that k6 does not run out of VUs too early.
if (__ENV.RATE) {
  plan.rate = parseInt(__ENV.RATE, 10);
  plan.vus = Math.max(plan.vus, plan.rate * 2);
}

function toMilliseconds(duration) {
  const match = /^(\d+)(s|m)$/.exec(duration);
  if (!match) {
    throw new Error(`Use a duration such as 30s or 10m, not ${duration}.`);
  }
  return parseInt(match[1], 10) * (match[2] === "m" ? 60000 : 1000);
}

export const options = {
  scenarios: {
    clicks: {
      executor: "constant-arrival-rate",
      exec: "click",
      rate: plan.rate,
      timeUnit: "1s",
      duration: plan.duration,
      preAllocatedVUs: plan.vus
    },
    // Five graph pages that read the graph and the balloon once a second.
    graphs: {
      executor: "constant-arrival-rate",
      exec: "readGraph",
      rate: 5,
      timeUnit: "1s",
      duration: plan.duration,
      preAllocatedVUs: 10
    },
    // One page that measures how long a click takes to reach the pages through SignalR.
    delay: {
      executor: "per-vu-iterations",
      exec: "measureDelay",
      vus: 1,
      iterations: 1,
      maxDuration: plan.duration
    }
  },
  // These limits are a first guess, written down so that each run says pass or fail.
  thresholds: {
    "http_req_failed{scenario:clicks}": ["rate<0.01"],
    "http_req_duration{scenario:clicks}": ["p(95)<500"],
    notify_delay: ["p(95)<2000"],
    // Without this, a run where SignalR never connected would pass the line above with no data.
    notify_samples: ["count>0"],
    "checks{check:hub connected}": ["rate==1"],
    // Always true. It only makes k6 print the number of click requests in the summary.
    "http_reqs{scenario:clicks}": ["count>=0"]
  }
};

const notifyDelay = new Trend("notify_delay", true);
const notifySamples = new Counter("notify_samples");
const rateLimited = new Counter("rate_limited");

// 学習メモ: k6 は1台の PC から送るので、そのままだと全員が同じ IP になり、IP ごとのレート制限(ADR-0008)ですぐ 429 になる。
// アプリは同じ PC からの接続の X-Forwarded-For を信用するので、VU ごとに別の IP を書いて、別々のスマホとして数えさせる。
// 198.18.0.0/15 は機器の性能試験用に予約された範囲(RFC 2544)で、実在の誰かの IP ではない。VU 番号は1から始まる。
function headersFor(vu) {
  return {
    "Content-Type": "application/json",
    "X-Forwarded-For": `198.18.${Math.floor(vu / 250)}.${(vu % 250) + 1}`
  };
}

// The same random ID for every click of one VU, like one browser.
const clientIds = {};
function clientIdFor(vu) {
  if (!clientIds[vu]) {
    clientIds[vu] = crypto.randomUUID();
  }
  return clientIds[vu];
}

function postClick(vu) {
  const response = http.post(`${BASE_URL}/api/clicks`, JSON.stringify({ clientId: clientIdFor(vu) }), {
    headers: headersFor(vu)
  });
  if (response.status === 429) {
    rateLimited.add(1);
  }
  check(response, { "click saved": (r) => r.status === 204 });
  return response;
}

export function click() {
  postClick(__VU);
}

export function readGraph() {
  const stats = http.get(`${BASE_URL}/api/stats`);
  const balloon = http.get(`${BASE_URL}/api/balloon`);
  check(stats, { "stats read": (r) => r.status === 200 });
  check(balloon, { "balloon read": (r) => r.status === 200 });
}

// SignalR messages end with this character (the JSON protocol's record separator).
const RS = "\u001e";

// 学習メモ: k6 には SignalR の部品がないので、SignalR の JSON の約束事を直接書いている。
// ① negotiate で接続の ID をもらう ② WebSocket でつなぎ、最初に使う形式(json)を伝え、空の返事 {} を受け取る ③ 届いたメッセージを RS で区切って読む。
// 遅れの測り方: 約2秒ごとに自分でクリックし、保存の応答が返った時刻から、次の ClicksChanged が届くまでの時間を測る。
// 通知は1秒ごとにまとめて送るので、この時間は0〜1秒に散らばるのが正しい(ADR-0006)。
// 応答を待つ間に通知の受け取りが止まらないように、http.asyncRequest を使う。http.post は終わるまで VU の処理全体を止めるので、
// その間に届いた通知は後で処理され、遅れが大きく出てしまう。
// 保存の直前に作られた通知が、応答のあとに届くこともある。その場合は少し小さく出るが、同じ PC の中なので差はわずか。
export function measureDelay() {
  const negotiate = http.post(`${BASE_URL}/hubs/wakuwaku/negotiate?negotiateVersion=1`);
  if (!check(negotiate, { "hub negotiated": (r) => r.status === 200 })) {
    check(null, { "hub connected": () => false });
    return;
  }
  const token = negotiate.json("connectionToken");
  const ws = new WebSocket(`${BASE_URL.replace(/^http/, "ws")}/hubs/wakuwaku?id=${token}`);
  const clickUrl = `${BASE_URL}/api/clicks`;
  const clickParams = { headers: headersFor(0) }; // VU 0 is not used by the clicking VUs.

  let isConnected = false;
  // The time the newest saved click was answered, until a message arrives after it.
  let waitingSince = null;

  ws.onopen = () => {
    ws.send(JSON.stringify({ protocol: "json", version: 1 }) + RS);

    // The server closes the connection if the client says nothing for 30 seconds.
    const ping = setInterval(() => ws.send(JSON.stringify({ type: 6 }) + RS), 10000);

    // 学習メモ: 2秒ちょうどの間隔だと、サーバーの1秒ごとの通知といつも同じずれで重なり、毎回ほぼ同じ値になってしまう(試したら毎回約20ms)。
    // 間隔を1.5〜2.5秒でばらつかせて、通知の周期のいろいろな位置でクリックする。
    let isStopped = false;
    let probe = null;
    const scheduleProbe = () => {
      probe = setTimeout(async () => {
        if (isConnected) {
          const response = await http.asyncRequest(
            "POST", clickUrl, JSON.stringify({ clientId: clientIdFor(0) }), clickParams);
          if (response.status === 204 && waitingSince === null) {
            waitingSince = Date.now();
          }
        }
        if (!isStopped) {
          scheduleProbe();
        }
      }, 1500 + Math.random() * 1000);
    };
    scheduleProbe();

    // Stop a little before the scenario ends, so the last result is not cut off.
    setTimeout(() => {
      isStopped = true;
      clearInterval(ping);
      clearTimeout(probe);
      ws.close();
    }, Math.max(toMilliseconds(plan.duration) - 5000, 1000));
  };

  ws.onmessage = (event) => {
    const now = Date.now();
    for (const text of event.data.split(RS)) {
      if (!text) {
        continue;
      }
      const message = JSON.parse(text);
      // The first reply is the handshake: an empty object means the server accepted the protocol.
      if (!isConnected) {
        isConnected = check(message, { "hub connected": (m) => m.error === undefined });
        continue;
      }
      if (message.type === 1 && message.target === "ClicksChanged" && waitingSince !== null) {
        notifyDelay.add(now - waitingSince);
        notifySamples.add(1);
        waitingSince = null;
      }
    }
  };

  ws.onerror = (event) => console.error(`WebSocket error: ${event.error}`);
}
