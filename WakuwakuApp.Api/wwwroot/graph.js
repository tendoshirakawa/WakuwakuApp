// Draws the per-minute and cumulative views of the graph, and saves the settings entered on the page.

// The color of a minute that belongs to no session.
const NO_SEGMENT_COLOR = "#ff8cc8";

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

// Reads the graph data from the API and redraws the graph. Returns whether the graph was updated.
async function loadGraph() {
  if (!chart) {
    showError("グラフの部品を読み込めませんでした。ネットワークを確認してください");
    return false;
  }

  try {
    // 学習メモ: Promise.all は2つのリクエストを同時に送り、両方の応答がそろってから次へ進む。
    // どちらかが失敗すると全体が失敗して catch に進むので、片方だけ新しいデータで描くことはない。
    [latestStats, latestSegments] = await Promise.all([getJson("/api/stats"), getJson("/api/segments")]);
    drawLegend();
    drawChart();
    errorMessage.hidden = true;
    return true;
  } catch {
    showError("グラフを読み込めませんでした");
    return false;
  }
}

// Shows the sessions inside the graph range in time order, such as "14:53-15:07 Azbil".
function drawLegend() {
  const from = new Date(latestStats.from);
  const to = new Date(latestStats.to);
  const items = latestSegments
    .filter((segment) => segment.startedAt && segment.endedAt)
    .filter((segment) => new Date(segment.startedAt) < to && new Date(segment.endedAt) > from)
    .sort((a, b) => new Date(a.startedAt) - new Date(b.startedAt))
    .map((segment) => {
      const item = document.createElement("li");
      const color = document.createElement("span");
      color.className = "legend-color";
      color.style.background = segment.color;
      const start = formatTime(new Date(segment.startedAt));
      const end = formatTime(new Date(segment.endedAt));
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

// Puts the saved settings into the viewer input and the range form.
async function loadSettings() {
  try {
    const settings = await getJson("/api/settings");
    viewerCount.value = settings.viewerCount ?? "";
    savedViewerCount = viewerCount.value;
    if (settings.graphStartAt && settings.graphEndAt) {
      rangeStart.value = toInputValue(settings.graphStartAt);
      rangeEnd.value = toInputValue(settings.graphEndAt);
    }
  } catch {
    showError("設定を読み込めませんでした");
  }
}

// Builds one row of the form for each session.
async function loadSegmentForm() {
  try {
    const segments = await getJson("/api/segments");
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
    showError("セッションを読み込めませんでした");
  }
}

// Sends a form to the API, then redraws the graph and shows the result next to the Apply button.
async function applySettings(url, body, submitButton, message, invalidText) {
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
      showError("視聴者数は1から1,000,000までの整数で入力してください");
      return;
    }
    if (!response.ok) {
      throw new Error(`HTTP ${response.status}`);
    }

    savedViewerCount = value;
    await loadGraph();
  } catch {
    // Going back to the saved value keeps the page the same as the database,
    // and lets the same number be entered again to retry.
    viewerCount.value = savedViewerCount;
    showError("視聴者数を保存できませんでした");
  } finally {
    viewerCount.readOnly = false;
  }
}

function saveRange(event) {
  event.preventDefault();
  applySettings(
    "/api/settings/graph-range",
    { startAt: toUtc(rangeStart.value), endAt: toUtc(rangeEnd.value) },
    rangeSubmit,
    rangeMessage,
    "終了は開始より後で、範囲は24時間以内にしてください");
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
    "名前を入れ、開始と終了は両方入れて、終了を開始より後にし、時間が重ならないようにしてください");
}

rangeForm.addEventListener("submit", saveRange);
segmentForm.addEventListener("submit", saveSegments);
viewToggle.addEventListener("click", toggleView);
viewerCount.addEventListener("change", saveViewerCount);

loadSettings();
loadSegmentForm();
loadGraph();
