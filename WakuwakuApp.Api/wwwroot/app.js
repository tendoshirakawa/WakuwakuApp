// Sends a click to the API when the button is pressed, shows a new word, and draws the shared balloon.

const CLIENT_ID_KEY = "wakuwaku-client-id";

// The balloon grows from its normal size up to this size just before it pops.
const MAX_BALLOON_SCALE = 1.8;

// The same length as the balloon-pop animation in index.html.
const POP_DURATION_MS = 450;

// How long the words and confetti from a pop stay on the page.
// The words take 1600 ms in index.html. The confetti take 1480 ms after a delay of up to 120 ms, which also ends by 1600 ms.
const BURST_DURATION_MS = 1600;

const CONFETTI_COUNT = 28;
const CONFETTI_COLORS = ["#ff69b4", "#ff9a76", "#f6c945", "#a47be0", "#3f9fe0", "#4cb782"];

// The number of words, besides ワクワク, that fly out of a popped balloon.
const BURST_WORD_COUNT = 4;

const button = document.getElementById("click-button");
const wordElement = document.getElementById("wakuwaku-word");
const errorMessage = document.getElementById("error-message");
const realtimeMessage = document.getElementById("realtime-message");
const balloon = document.getElementById("balloon");
const burst = document.getElementById("burst");

const clientId = getClientId();

// The number of pops already shown. Null until the first state arrives, and while disconnected.
let shownPopCount = null;

// The newest total seen. It is used to ignore a late response to an older request.
let latestTotalClicks = null;

let popTimer = null;
let burstTimer = null;

// Returns a random ID for this browser. It is saved so that it stays the same after a reload.
function getClientId() {
  let id = localStorage.getItem(CLIENT_ID_KEY);
  if (!id) {
    id = crypto.randomUUID();
    localStorage.setItem(CLIENT_ID_KEY, id);
  }
  return id;
}

// Shows a random word that is different from the current one.
function showWord() {
  const choices = WAKUWAKU_WORDS.filter((word) => word !== wordElement.textContent);
  wordElement.textContent = choices[randomIndex(choices.length)];
  wordElement.classList.remove("is-showing");
  // Force a reflow so the animation restarts on every click.
  void wordElement.offsetWidth;
  wordElement.classList.add("is-showing");
}

// Draws the balloon. It pops if the number of pops has gone up since the last state.
// 学習メモ: 全員の画面が同じ通知を受けるので、通信の遅れの差を除いて同時に破裂する。破裂の判定は各画面で PopCount を比べるだけで済む。
// 開いた直後や再接続のあとは、前の値と比べられない、または途中の変化を見ていないので、破裂させない。
function drawBalloon(state, canPop) {
  // 学習メモ: 通知は順番どおりに届くが、GET の応答は通知より遅れて届くことがある。
  // 合計は増えるだけなので、合計が小さい GET の応答は古いデータと分かる。採用すると同じ破裂が2回出てしまう。
  if (!canPop && latestTotalClicks !== null && state.totalClicks < latestTotalClicks) {
    return;
  }
  latestTotalClicks = state.totalClicks;

  const hasPopped = canPop && shownPopCount !== null && state.popCount > shownPopCount;
  shownPopCount = state.popCount;

  // The pop comes first. It turns the transition off, so the size change below does not compete with it.
  if (hasPopped) {
    balloon.classList.remove("is-popping");
    // Force a reflow so the animation restarts, the same as in showWord.
    void balloon.offsetWidth;
    balloon.classList.add("is-popping");

    // 学習メモ: animationend ではなくタイマーでクラスを外す。裏のタブではアニメーションが進まず animationend が来ないので、
    // クラスが残ると、タブに戻ったときに遅れて破裂してしまう。外すとふくらむ動き(transition)も元に戻る。
    clearTimeout(popTimer);
    popTimer = setTimeout(() => balloon.classList.remove("is-popping"), POP_DURATION_MS);

    showBurst();
  }

  // 学習メモ: CSS の変数に大きさを入れると、CSS の transform と transition が動きを担当する。
  const fullness = state.progress / state.clicksPerBurst;
  balloon.style.setProperty("--balloon-scale", 1 + fullness * (MAX_BALLOON_SCALE - 1));
}

// Throws ワクワク, a few words and confetti out of the popped balloon.
// 学習メモ: 飛ぶ方向や色は JavaScript で1つずつ乱数で決め、CSS の変数(--x など)に入れる。動きそのものは CSS のアニメーションが担当する。
// 見えていないタブでは作らない。アニメーションが進まないまま、戻ったときに遅れて飛び出すのを防ぐため(風船の後片付けと同じ理由)。
function showBurst() {
  if (document.hidden) {
    return;
  }

  const pieces = [createBurstWord("ワクワク", 0, -30, true)];

  const words = WAKUWAKU_WORDS.filter((word) => word !== "ワクワク");
  for (let i = 0; i < BURST_WORD_COUNT; i++) {
    const word = words[randomIndex(words.length)];
    // Spread the words around the balloon at even angles, with a little randomness.
    const angle = (i / BURST_WORD_COUNT) * 2 * Math.PI + Math.random() * 0.6;
    pieces.push(createBurstWord(word, Math.cos(angle) * 80, Math.sin(angle) * 80 - 30, false));
  }

  for (let i = 0; i < CONFETTI_COUNT; i++) {
    pieces.push(createConfetti());
  }

  // 学習メモ: replaceChildren は前の破裂の残りを消してから入れる。続けて破裂しても、部品が増え続けない。
  burst.replaceChildren(...pieces);
  clearTimeout(burstTimer);
  burstTimer = setTimeout(() => burst.replaceChildren(), BURST_DURATION_MS);
}

function createBurstWord(text, x, y, isMain) {
  const word = document.createElement("span");
  word.className = isMain ? "burst-word is-main" : "burst-word";
  word.dir = "auto";
  word.textContent = text;
  word.style.setProperty("--x", `${x}px`);
  word.style.setProperty("--y", `${y}px`);
  return word;
}

function createConfetti() {
  const piece = document.createElement("span");
  piece.className = "confetti";
  const angle = Math.random() * 2 * Math.PI;
  const distance = 60 + Math.random() * 70;
  piece.style.setProperty("--x", `${Math.cos(angle) * distance}px`);
  piece.style.setProperty("--y", `${Math.sin(angle) * distance - 40}px`);
  piece.style.setProperty("--r", `${Math.round(Math.random() * 720 - 360)}deg`);
  piece.style.setProperty("--delay", `${Math.round(Math.random() * 120)}ms`);
  piece.style.background = CONFETTI_COLORS[randomIndex(CONFETTI_COLORS.length)];
  return piece;
}

// Returns a random whole number from 0 up to, but not including, max.
function randomIndex(max) {
  return Math.floor(Math.random() * max);
}

async function loadBalloon() {
  const response = await fetch("/api/balloon");
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}`);
  }
  drawBalloon(await response.json(), false);
}

// A failed load is shown like a lost connection.
async function refreshBalloon() {
  try {
    await loadBalloon();
  } catch {
    showRealtimeProblem("風船の状態を読み込めませんでした");
  }
}

function showRealtimeProblem(message) {
  realtimeMessage.textContent = message;
  realtimeMessage.hidden = false;
}

// Sends one click. The word is shown only after the server has saved the click.
async function sendClick() {
  try {
    // 学習メモ: この fetch を実行した瞬間に、ブラウザからサーバーへ HTTP リクエストを送る。
    // await はサーバーの応答が返るまで次の行に進まずに待つ。止まるのは sendClick の中だけで、画面は固まらない。F12 の Network タブで clicks と 204 を確認できる。
    const response = await fetch("/api/clicks", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ clientId })
    });

    // 学習メモ: 429 はサーバーが壊れたのではなく、押す速さが制限を超えたという意味。少し待てばまた保存できるので、別の文言にする。
    // 1秒あたりの回数は1台の IP 全体で数えるので、同じ Wi-Fi の人が一斉に押しても出ることがある。
    if (response.status === 429) {
      showClickError("押すのが速すぎます。少しゆっくり押してください");
      return;
    }

    // fetch does not fail on an HTTP error such as 500, so check the status here.
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }

    errorMessage.hidden = true;
    showWord();
  } catch {
    showClickError("保存できませんでした");
  }
}

function showClickError(message) {
  errorMessage.textContent = message;
  errorMessage.hidden = false;
}

// 学習メモ: ボタンが押されると、この設定によって sendClick が呼ばれる。
button.addEventListener("click", sendClick);

refreshBalloon();
startRealtime({
  handlers: {
    ClicksChanged: (state) => {
      realtimeMessage.hidden = true;
      drawBalloon(state, true);
    }
  },
  onConnected: () => {
    realtimeMessage.hidden = true;
    refreshBalloon();
  },
  onProblem: (message) => {
    // Changes made while disconnected are not seen, so they must not look like a new pop afterwards.
    shownPopCount = null;
    showRealtimeProblem(message);
  }
});
