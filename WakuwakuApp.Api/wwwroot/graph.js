// Draws the per-minute and cumulative views of the graph, and saves the settings entered on the page.

// The color of a minute that belongs to no session.
const NO_SEGMENT_COLOR = "#ff8cc8";

// When the page is opened, the graph shows this much time before and after now.
const HALF_RANGE_MS = 60 * 60 * 1000;

const chartTitle = document.getElementById("chart-title");
const chartCanvas = document.getElementById("click-chart");
const errorMessage = document.getElementById("error-message");
const legend = document.getElementById("legend");
const rangeForm = document.getElementById("range-form");
const rangeStart = document.getElementById("range-start");
const rangeEnd = document.getElementById("range-end");
const rangeSubmit = document.getElementById("range-submit");
const rangeMessage = document.getElementById("range-message");
const segmentForm = document.getElementById("segment-form");
const segmentRows = document.getElementById("segment-rows");
const segmentRowTemplate = document.getElementById("segment-row-template");
const segmentSubmit = document.getElementById("segment-submit");
const segmentMessage = document.getElementById("segment-message");
const popCount = document.getElementById("pop-count");
const viewerCount = document.getElementById("viewer-count");
const perViewer = document.getElementById("per-viewer");
const viewToggle = document.getElementById("view-toggle");
const viewToggleLabel = document.getElementById("view-toggle-label");
const viewToggleLabelEn = document.getElementById("view-toggle-label-en");

// The latest data from the API. Switching the view redraws this without calling the API again.
let latestStats = null;
let latestSegments = [];
let isCumulativeView = false;

// The last saved viewer count, used to put the input back after a failed save.
let savedViewerCount = "";

// The newest total of clicks seen, used to ignore a late balloon response.
let latestTotalClicks = null;

// The range this page shows, as UTC times. It starts as an hour either side of the time the page was opened,
// and changes when a GraphRangeChanged message arrives, which the server sends each time someone presses Apply.
// A range saved while this page is not connected is not shown, in the same way as a range saved before the page was opened.
let viewRange = null;

// Whether a form has changes that have not been saved. Updates from other pages leave these forms alone.
let hasUnsavedViewerCount = false;
let hasUnsavedRange = false;
let hasUnsavedSegments = false;

// The current problems, one for each cause, such as "graph" or "realtime".
// 学習メモ: エラーの原因ごとに Map に入れる。1つが直っても、まだ続いている別の問題の表示は残せる。
const errors = new Map();

// 学習メモ: Chart は graph.html で読み込んだ Chart.js が用意する。最初は空のグラフを作り、データはあとから入れる。
// CDN から読み込めないと Chart がなく、ここで止まると設定欄まで動かなくなる。そのため typeof で先に確かめている。
const chart = typeof Chart === "undefined" ? null : new Chart(chartCanvas, {
  type: "bar",
  data: {
    labels: [],
    datasets: [{ data: [], backgroundColor: NO_SEGMENT_COLOR }]
  },
  options: {
    maintainAspectRatio: false,
    animation: false,
    plugins: { legend: { display: false } },
    scales: {
      x: { ticks: { maxRotation: 0, autoSkipPadding: 16 } },
      y: {
        beginAtZero: true,
        ticks: { precision: 0 },
        title: { display: true, text: "クリック数 (Clicks)" }
      }
    }
  }
});

// 学習メモ: API の時刻は UTC だが、new Date に渡すとブラウザの地域の時刻で表示できる。
function formatTime(date) {
  return date.toLocaleTimeString("ja-JP", { hour: "2-digit", minute: "2-digit" });
}

function formatDate(date) {
  return date.toLocaleDateString("ja-JP", { month: "2-digit", day: "2-digit" });
}

// Turns a UTC time from the API into the local format that datetime-local inputs use.
function toInputValue(isoTime) {
  const date = new Date(isoTime);
  const localTime = new Date(date.getTime() - date.getTimezoneOffset() * 60000);
  return localTime.toISOString().slice(0, 16);
}

// 学習メモ: datetime-local の値には地域の情報がない。new Date が地域の時刻として読み、toISOString が UTC に直す。
function toUtc(inputValue) {
  return inputValue ? new Date(inputValue).toISOString() : null;
}

function setError(cause, message) {
  errors.set(cause, message);
  drawErrors();
}

function clearError(cause) {
  errors.delete(cause);
  drawErrors();
}

function drawErrors() {
  const text = [...errors.values()].join(" / ");

  // The text is set only when it changes, because a screen reader may read the alert again.
  if (errorMessage.textContent !== text) {
    errorMessage.textContent = text;
  }
  errorMessage.hidden = errors.size === 0;
}

// Wraps a load function so that only one copy runs at a time.
// A call made during a run queues one more run. Every caller gets the result of the first run that starts after the call.
// 学習メモ: 通知のたびに取得すると、応答が遅いときにリクエストが積み上がり、順番も入れ替わる。
// 1つずつ実行すれば順番は入れ替わらない。何回通知が来ても、終わったあとに1回取れば最新になる。
// 呼び出した人は、自分の呼び出しのあとに始まった取得の結果を受け取る。だから通知が続いても待ちが終わらなくなることはない。
function runOneAtATime(load) {
  let running = null;
  let queued = null;

  function start() {
    running = load().finally(() => {
      running = null;
    });
    return running;
  }

  function startQueued() {
    queued = null;
    return start();
  }

  return function () {
    // This check comes first. There is a gap between one run ending and the queued run starting,
    // and a call in that gap must not start a second run.
    if (queued) {
      return queued;
    }
    if (!running) {
      return start();
    }
    queued = running.then(startQueued, startQueued);
    return queued;
  };
}

async function getJson(url) {
  const response = await fetch(url);
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}`);
  }
  return response.json();
}

// Reads the graph data from the API and redraws the graph. Returns whether the graph was updated.
const loadGraph = runOneAtATime(async () => {
  if (!chart) {
    setError("graph", "グラフの部品を読み込めませんでした。ネットワークを確認してください");
    return false;
  }

  try {
    // 学習メモ: Promise.all は2つのリクエストを同時に送り、両方の応答がそろってから次へ進む。
    // どちらかが失敗すると全体が失敗して catch に進むので、片方だけ新しいデータで描くことはない。
    const statsUrl = `/api/stats?from=${encodeURIComponent(viewRange.from)}&to=${encodeURIComponent(viewRange.to)}`;
    [latestStats, latestSegments] = await Promise.all([getJson(statsUrl), getJson("/api/segments")]);
    drawLegend();
    drawChart();
    clearError("graph");
    return true;
  } catch {
    setError("graph", "グラフを読み込めませんでした");
    return false;
  }
});

// Shows the sessions inside the graph range in time order, such as "14:53-15:07 Azbil".
// A session with no end is shown as "14:53- Azbil".
function drawLegend() {
  const from = new Date(latestStats.from);
  const to = new Date(latestStats.to);
  const started = latestSegments
    .filter((segment) => segment.startedAt)
    .sort((a, b) => new Date(a.startedAt) - new Date(b.startedAt));
  // 学習メモ: 終了が空のセッションは、次のセッションの開始まで続く(サーバーの StatsService と同じ決まり)。
  // 範囲に入るかを判断するときだけ、この終わりを使う。後にセッションがなければ、いつまでも続くものとして扱う。
  const items = started
    .map((segment, index) => {
      const next = started[index + 1];
      const endsAt = segment.endedAt ?? next?.startedAt;
      return { segment, endsAt: endsAt ? new Date(endsAt) : null };
    })
    .filter(({ segment, endsAt }) => new Date(segment.startedAt) < to && (endsAt === null || endsAt > from))
    .map(({ segment }) => {
      const item = document.createElement("li");
      const color = document.createElement("span");
      color.className = "legend-color";
      color.style.background = segment.color;
      const start = formatTime(new Date(segment.startedAt));
      const end = segment.endedAt ? formatTime(new Date(segment.endedAt)) : "";
      // 学習メモ: append に文字列を渡すと、HTML ではなく文字として追加される。名前にタグが入っていても動作しない。
      item.append(color, `${start}-${end} ${segment.name}`);
      return item;
    });
  legend.replaceChildren(...items);
}

// Draws the latest data as either the per-minute view or the cumulative view.
function drawChart() {
  if (!latestStats) {
    return;
  }

  const from = new Date(latestStats.from);
  const to = new Date(latestStats.to);
  // The date of the end is shown only when the range crosses midnight.
  const end = formatDate(from) === formatDate(to)
    ? formatTime(to)
    : `${formatDate(to)} ${formatTime(to)}`;
  const description = isCumulativeView
    ? "の積算クリック数 Cumulative clicks"
    : "のクリック数(60秒間隔) Clicks (60s interval)";
  const colorById = new Map(latestSegments.map((segment) => [segment.id, segment.color]));

  chartTitle.textContent = `${formatDate(from)} ${formatTime(from)} 〜 ${end} ${description}`;
  // The clicks per viewer are shown only in the cumulative view, between the title and the graph.
  // The line stays on the page when empty, so that the graph and the button do not move when the view changes.
  const clicksPerViewer = latestStats.clicksPerViewer;
  perViewer.textContent = isCumulativeView && clicksPerViewer !== null
    ? `1人あたり ${clicksPerViewer.toFixed(1)} クリック Clicks per viewer`
    : "";
  chart.options.scales.y.title.text = isCumulativeView ? "積算クリック数 (Cumulative clicks)" : "クリック数 (Clicks)";
  chartCanvas.setAttribute("aria-label", isCumulativeView ? "積算クリック数の棒グラフ" : "1分ごとのクリック数の棒グラフ");
  chart.data.labels = latestStats.minutes.map((minute) => formatTime(new Date(minute.minute)));
  chart.data.datasets[0].data = latestStats.minutes.map(
    (minute) => (isCumulativeView ? minute.cumulative : minute.count));
  // 学習メモ: backgroundColor に配列を渡すと、棒ごとに色を変えられる。どの分がどのセッションかはサーバーが決めている。
  chart.data.datasets[0].backgroundColor = latestStats.minutes.map(
    (minute) => colorById.get(minute.segmentId) ?? NO_SEGMENT_COLOR);
  chart.update();
}

// Switches between the two views. The button shows the view it will switch to.
function toggleView() {
  isCumulativeView = !isCumulativeView;
  viewToggleLabel.textContent = isCumulativeView ? "推移表示" : "積算表示";
  viewToggleLabelEn.textContent = isCumulativeView ? "Per-minute View" : "Cumulative View";
  drawChart();
}

// Shows an hour either side of now, in the graph and in the range form. This runs once, when the page is opened.
// 学習メモ: setSeconds(0, 0) で秒とミリ秒を0にし、分の始まりにそろえる。今の分が範囲に入るので、押した分がすぐ棒に出る。
// サーバーも、範囲が送られず保存もされていないときは、同じ前後1時間を使う(StatsService)。
function showRangeAroundNow() {
  const now = new Date();
  now.setSeconds(0, 0);
  setViewRange(
    new Date(now.getTime() - HALF_RANGE_MS).toISOString(),
    new Date(now.getTime() + HALF_RANGE_MS).toISOString());
}

// Changes the range this page shows, and puts it in the form unless the form has changes that have not been saved.
function setViewRange(from, to) {
  viewRange = { from, to };
  if (!hasUnsavedRange) {
    rangeStart.value = toInputValue(from);
    rangeEnd.value = toInputValue(to);
  }
}

// Puts the saved viewer count into its input. The saved range is not used here (see viewRange).
// 学習メモ: フォーカスではなく「未保存の変更があるか」で判断する。
// フォーカスで判断すると、別の欄の反映で通知が来たときに、書きかけの欄が DB の値で消えてしまう。
const loadSettings = runOneAtATime(async () => {
  try {
    const settings = await getJson("/api/settings");
    savedViewerCount = String(settings.viewerCount ?? "");

    if (!hasUnsavedViewerCount) {
      viewerCount.value = savedViewerCount;
    }

    clearError("settings");
  } catch {
    setError("settings", "設定を読み込めませんでした");
  }
});

// Builds one row of the form for each session.
const loadSegmentForm = runOneAtATime(async () => {
  try {
    const segments = await getJson("/api/segments");
    clearError("segments");

    // Rebuilding the rows would lose changes that have not been saved.
    if (hasUnsavedSegments) {
      return;
    }

    const rows = segments.map((segment) => {
      // 学習メモ: content.cloneNode(true) で template の中身を丸ごと複製する。行の id は dataset に持たせる。
      const row = segmentRowTemplate.content.cloneNode(true).querySelector(".segment-row");
      row.dataset.id = segment.id;
      const name = row.querySelector(".segment-name");
      const start = row.querySelector(".segment-start");
      const end = row.querySelector(".segment-end");
      name.value = segment.name;
      start.value = segment.startedAt ? toInputValue(segment.startedAt) : "";
      end.value = segment.endedAt ? toInputValue(segment.endedAt) : "";

      // Each label is tied to its input, so that a screen reader names the field.
      const inputs = [name, start, end];
      row.querySelectorAll("label").forEach((label, index) => {
        inputs[index].id = `segment-${segment.id}-field-${index}`;
        label.htmlFor = inputs[index].id;
      });
      return row;
    });
    segmentRows.replaceChildren(...rows);
  } catch {
    setError("segments", "セッションを読み込めませんでした");
  }
});

// Shows how many balloons everyone has popped.
function drawPopCount(balloon) {
  latestTotalClicks = balloon.totalClicks;
  popCount.textContent = balloon.popCount.toLocaleString("ja-JP");
  clearError("balloon");
}

const loadBalloon = runOneAtATime(async () => {
  try {
    const balloon = await getJson("/api/balloon");

    // The total only goes up, so a smaller total is a late response. A message has already shown newer data.
    if (latestTotalClicks === null || balloon.totalClicks >= latestTotalClicks) {
      drawPopCount(balloon);
    }
    clearError("balloon");
  } catch {
    setError("balloon", "風船の数を読み込めませんでした");
  }
});

// Brings the whole page up to date.
function refreshAll() {
  loadSettings();
  loadSegmentForm();
  loadBalloon();
  loadGraph();
}


// Sends a form to the API, then redraws the graph and shows the result next to the Apply button.
async function applySettings(url, body, submitButton, message, invalidText, onSaved) {
  message.textContent = "";
  submitButton.disabled = true;

  try {
    const response = await fetch(url, {
      method: "PUT",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(body)
    });

    if (response.status === 400) {
      message.textContent = invalidText;
      return;
    }
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }

    onSaved();

    // The values are saved at this point, so a failed redraw is reported separately.
    const isUpdated = await loadGraph();
    message.textContent = isUpdated ? "反映しました" : "保存しましたが、グラフを更新できませんでした";
  } catch {
    message.textContent = "保存できませんでした";
  } finally {
    submitButton.disabled = false;
  }
}

// Saves the viewer count when the input is confirmed, then works out the clicks per viewer again.
// 学習メモ: change は入力が確定したとき(Enter やフォーカスが外れたとき、増減の矢印を使ったとき)に起きる。入力の1文字ごとには起きない。
async function saveViewerCount() {
  // The value is read once, because the input could change while the request is running.
  const value = viewerCount.value;
  // 学習メモ: 送信中は入力を止める。連続で送るとサーバーの処理の順番が入れ替わり、DB と画面の値がずれることがあるため。
  // disabled だとフォーカスが外れて矢印キーで続けて増やせないので、readOnly を使っている。
  viewerCount.readOnly = true;

  try {
    const response = await fetch("/api/settings/viewer-count", {
      method: "PUT",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ viewerCount: Number(value) })
    });

    if (response.status === 400) {
      viewerCount.value = savedViewerCount;
      setError("viewerCount", "視聴者数は1から1,000,000までの整数で入力してください");
      return;
    }
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }

    savedViewerCount = value;
    clearError("viewerCount");
    await loadGraph();
  } catch {
    // Going back to the saved value keeps the page the same as the database,
    // and lets the same number be entered again to retry.
    viewerCount.value = savedViewerCount;
    setError("viewerCount", "視聴者数を保存できませんでした");
  } finally {
    viewerCount.readOnly = false;
    hasUnsavedViewerCount = false;

    // A message from another page may have been skipped during the save.
    loadSettings();
  }
}

// 学習メモ: 値を打ってフォーカスを外すと、blur の前に change が起きて保存される。
// ただし打ち直して元の値に戻したときは change が起きないので、ここで未保存の印を消す。
function cancelViewerCountEdit() {
  if (!viewerCount.readOnly) {
    hasUnsavedViewerCount = false;
    viewerCount.value = savedViewerCount;
  }
}

function saveRange(event) {
  event.preventDefault();
  const range = { startAt: toUtc(rangeStart.value), endAt: toUtc(rangeEnd.value) };
  applySettings(
    "/api/settings/graph-range",
    range,
    rangeSubmit,
    rangeMessage,
    "終了は開始より後で、範囲は24時間以内にしてください",
    () => {
      // The GraphRangeChanged message also sets this, but it may come after the graph is redrawn below.
      hasUnsavedRange = false;
      setViewRange(range.startAt, range.endAt);
    });
}

function saveSegments(event) {
  event.preventDefault();
  const segments = [...segmentRows.querySelectorAll(".segment-row")].map((row) => ({
    id: Number(row.dataset.id),
    name: row.querySelector(".segment-name").value,
    startedAt: toUtc(row.querySelector(".segment-start").value),
    endedAt: toUtc(row.querySelector(".segment-end").value)
  }));
  applySettings(
    "/api/segments",
    { segments },
    segmentSubmit,
    segmentMessage,
    "名前を入れてください。終了だけは入れられません。終了は開始より後にし、時間が重ならないようにしてください",
    () => {
      hasUnsavedSegments = false;
      loadSegmentForm();
    });
}

// 学習メモ: input は1文字ごとに起きる。行はあとから作られるが、イベントは親の form まで伝わるので form で受け取れる。
rangeForm.addEventListener("input", () => {
  hasUnsavedRange = true;
});
segmentForm.addEventListener("input", () => {
  hasUnsavedSegments = true;
});
viewerCount.addEventListener("input", () => {
  hasUnsavedViewerCount = true;
  clearError("viewerCount");
});
viewerCount.addEventListener("blur", cancelViewerCountEdit);

rangeForm.addEventListener("submit", saveRange);
segmentForm.addEventListener("submit", saveSegments);
viewToggle.addEventListener("click", toggleView);
viewerCount.addEventListener("change", saveViewerCount);

showRangeAroundNow();
refreshAll();
startRealtime({
  handlers: {
    ClicksChanged: (balloon) => {
      drawPopCount(balloon);
      loadGraph();
    },
    SettingsChanged: refreshAll,
    GraphRangeChanged: (range) => {
      setViewRange(range.startAt, range.endAt);
      loadGraph();
    }
  },
  onConnected: () => {
    clearError("realtime");
    refreshAll();
  },
  onProblem: (message) => setError("realtime", message)
});
