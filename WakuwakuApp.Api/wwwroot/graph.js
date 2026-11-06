// Draws the graph of clicks per minute, and saves the graph range entered at the bottom of the page.

const BAR_COLOR = "#ff8cc8";

const chartTitle = document.getElementById("chart-title");
const errorMessage = document.getElementById("error-message");
const rangeForm = document.getElementById("range-form");
const rangeStart = document.getElementById("range-start");
const rangeEnd = document.getElementById("range-end");
const rangeSubmit = document.getElementById("range-submit");
const rangeMessage = document.getElementById("range-message");

// 学習メモ: Chart は graph.html で読み込んだ Chart.js が用意する。最初は空のグラフを作り、データはあとから入れる。
// CDN から読み込めないと Chart がなく、ここで止まると設定欄まで動かなくなる。そのため typeof で先に確かめている。
const chart = typeof Chart === "undefined" ? null : new Chart(document.getElementById("click-chart"), {
  type: "bar",
  data: {
    labels: [],
    datasets: [{ data: [], backgroundColor: BAR_COLOR }]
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

function showError(message) {
  errorMessage.textContent = message;
  errorMessage.hidden = false;
}

async function getJson(url) {
  const response = await fetch(url);
  if (!response.ok) {
    throw new Error(`HTTP ${response.status}`);
  }
  return response.json();
}

// Reads the stats from the API and redraws the graph.
async function loadStats() {
  if (!chart) {
    showError("グラフの部品を読み込めませんでした。ネットワークを確認してください");
    return;
  }

  try {
    const stats = await getJson("/api/stats");
    const from = new Date(stats.from);
    const to = new Date(stats.to);
    // The date of the end is shown only when the range crosses midnight.
    const end = formatDate(from) === formatDate(to)
      ? formatTime(to)
      : `${formatDate(to)} ${formatTime(to)}`;

    chartTitle.textContent =
      `${formatDate(from)} ${formatTime(from)} 〜 ${end} のクリック数(60秒間隔) Clicks (60s interval)`;
    chart.data.labels = stats.minutes.map((minute) => formatTime(new Date(minute.minute)));
    chart.data.datasets[0].data = stats.minutes.map((minute) => minute.count);
    chart.update();
    errorMessage.hidden = true;
  } catch {
    showError("グラフを読み込めませんでした");
  }
}

// Puts the saved range into the form.
async function loadSettings() {
  try {
    const settings = await getJson("/api/settings");
    if (settings.graphStartAt && settings.graphEndAt) {
      rangeStart.value = toInputValue(settings.graphStartAt);
      rangeEnd.value = toInputValue(settings.graphEndAt);
    }
  } catch {
    showError("設定を読み込めませんでした");
  }
}

// Saves the range when the Apply button is pressed, then redraws the graph.
async function saveRange(event) {
  event.preventDefault();
  rangeMessage.textContent = "";
  rangeSubmit.disabled = true;

  try {
    // 学習メモ: datetime-local の値には地域の情報がない。new Date が地域の時刻として読み、toISOString が UTC に直す。
    const response = await fetch("/api/settings/graph-range", {
      method: "PUT",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        startAt: new Date(rangeStart.value).toISOString(),
        endAt: new Date(rangeEnd.value).toISOString()
      })
    });

    if (response.status === 400) {
      rangeMessage.textContent = "終了は開始より後で、範囲は24時間以内にしてください";
      return;
    }
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }

    rangeMessage.textContent = "反映しました";
    await loadStats();
  } catch {
    rangeMessage.textContent = "保存できませんでした";
  } finally {
    rangeSubmit.disabled = false;
  }
}

rangeForm.addEventListener("submit", saveRange);

loadSettings();
loadStats();
