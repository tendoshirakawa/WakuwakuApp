// Sends a click to the API when the button is pressed, then shows a new word.

// W-03 will replace this fixed value with the session the user selects.
const SESSION_ID = 1;
const CLIENT_ID_KEY = "wakuwaku-client-id";

// Words for excitement from languages of countries that took part in Expo 2025.
const WAKUWAKU_WORDS = [
  "わくわく", // Japanese
  "ตื่นเต้น", // Thai
  "설레다", // Korean
  "háo hức", // Vietnamese
  "期待", // Chinese
  "उत्साह", // Hindi
  "Vorfreude", // German
  "ilusión", // Spanish
  "ekscytacja", // Polish
  "empolgação", // Portuguese
  "heyecan", // Turkish
  "התרגשות", // Hebrew
  "shauku", // Swahili
  "ihiihi", // Maori
  "አስደናቂ" // Amharic
];

const button = document.getElementById("click-button");
const wordElement = document.getElementById("wakuwaku-word");
const errorMessage = document.getElementById("error-message");

const clientId = getClientId();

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
  wordElement.textContent = choices[Math.floor(Math.random() * choices.length)];
  wordElement.classList.remove("is-showing");
  // Force a reflow so the animation restarts on every click.
  void wordElement.offsetWidth;
  wordElement.classList.add("is-showing");
}

// Sends one click. The word is shown only after the server has saved the click.
async function sendClick() {
  try {
    // 学習メモ: この fetch を実行した瞬間に、ブラウザからサーバーへ HTTP リクエストを送る。
    // await はサーバーの応答が返るまで次の行に進まずに待つ。F12 の Network タブで clicks と 204 を確認できる。
    const response = await fetch(`/api/sessions/${SESSION_ID}/clicks`, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ clientId })
    });

    // fetch does not fail on an HTTP error such as 500, so check the status here.
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }

    errorMessage.hidden = true;
    showWord();
  } catch {
    errorMessage.hidden = false;
  }
}

// 学習メモ: ボタンが押されると、この設定によって sendClick が呼ばれる。
button.addEventListener("click", sendClick);
