import { get, post, repeat } from "./api.js";
import { add, addButton, fillTable, find, seconds } from "./page.js";
import { onMapClick, showEmergencies, showPin, showVehicles } from "./map.js";

const statusText = {
  1: "Free, driving to the station",
  2: "Free at the station",
  3: "On the way to the patient",
  4: "With the patient",
  7: "Driving to the hospital",
  8: "Handing over at the hospital"
};

let vehicles = [];
let emergencies = [];
let distances = [];
let selectedId = null;
let lastList = "";
let lastQuestion = "";

async function refresh() {
  vehicles = await get("/api/vehicles");
  emergencies = await get("/api/emergencies");

  const waiting = emergencies.filter(e => e.status === "Waiting");
  const selected = waiting.find(e => e.id === selectedId) ?? waiting[0];
  selectedId = selected?.id ?? null;
  await refreshDistances();

  showVehicles(vehicles);
  for (const v of vehicles) drawVehicle(v);
  drawEmergencies();
  drawHistory(await get("/api/emergencies/history"));
  find("selected-text").textContent = selected
    ? `Distance to no. ${selected.id}, ${selected.description}:`
    : "No emergency is waiting.";
}

async function refreshDistances() {
  const tenSeconds = Math.floor(Date.now() / 10000);
  const question = JSON.stringify([selectedId, vehicles.map(v => v.statusCode), tenSeconds]);
  if (selectedId !== null && question === lastQuestion) return;

  distances = selectedId === null ? [] : await get(`/api/emergencies/${selectedId}/distances`);
  lastQuestion = question;
}

async function change(url, data) {
  const worked = await post(url, data);
  await refresh();
  return worked;
}

function drawVehicle(v) {
  const row = find(`row-${v.id}`) ?? createRow(v);
  const emergency = emergencies.find(e => e.vehicleId === v.id);

  const code = row.querySelector(".code");
  code.textContent = v.statusCode;
  code.classList.toggle("busy", !v.isFree);

  let text = statusText[v.statusCode];
  if (emergency) text += `, no. ${emergency.id}`;
  if (v.secondsToArrival !== null) text += `, arrives in ${v.secondsToArrival} s`;
  row.querySelector("small").textContent = text;

  const distance = v.isFree ? distances.find(d => d.vehicleId === v.id) : undefined;
  const nearest = distance !== undefined && distance === distances[0];
  const distanceText = row.querySelector(".distance");
  distanceText.textContent = distance ? `${(distance.meters / 1000).toFixed(1)} km${nearest ? ", nearest" : ""}` : "";
  distanceText.classList.toggle("nearest", nearest);
  row.querySelector("button").disabled = distance === undefined;
}

function createRow(v) {
  const row = add(find("vehicles"), "li", "", "");
  row.id = `row-${v.id}`;
  add(row, "span", "code", "");
  const text = add(row, "div", "text", v.name);
  add(text, "small", "", "");
  add(row, "span", "distance", "");
  addButton(row, "Send", "", () => change(`/api/emergencies/${selectedId}/send/${v.id}`))
    .setAttribute("aria-label", `Send ${v.name}`);
  return row;
}

function drawEmergencies() {
  const newList = JSON.stringify([emergencies, selectedId, vehicles.map(v => v.statusCode)]);
  if (newList === lastList) return;
  lastList = newList;

  const list = find("emergencies");
  list.replaceChildren();
  if (emergencies.length === 0) add(list, "li", "", "Nothing to do. Create an emergency.");

  for (const e of emergencies) {
    const selected = e.id === selectedId;
    const vehicle = vehicles.find(v => v.id === e.vehicleId);
    const row = add(list, "li", selected ? "selected" : "", "");
    add(row, "span", `number p${e.priority}`, e.id);
    const text = add(row, "div", "text", e.description);
    const state = vehicle ? `${vehicle.name}, status ${vehicle.statusCode}` : "Waiting for an ambulance";
    add(text, "small", "", `Priority ${e.priority}. ${state}`);

    if (!vehicle && !selected) addButton(row, "Select", "", () => { selectedId = e.id; refresh(); });
    if (!vehicle || vehicle.statusCode === 3)
      addButton(row, "Cancel", "quiet", () => change(`/api/emergencies/${e.id}/cancel`));
  }

  const onMap = emergencies.filter(e => !vehicles.some(v => v.id === e.vehicleId && v.statusCode >= 7));
  showEmergencies(onMap, selectedId);
}

function drawHistory(history) {
  const nameOf = id => vehicles.find(v => v.id === id)?.name ?? "-";
  fillTable(find("history"), history.map(e =>
    [e.id, e.description, e.priority, nameOf(e.vehicleId), e.status, seconds(e.responseSeconds)]));
}

const movePin = () => showPin(Number(find("lat").value), Number(find("lng").value));
find("lat").oninput = movePin;
find("lng").oninput = movePin;
movePin();

onMapClick((lat, lng) => {
  find("lat").value = lat.toFixed(5);
  find("lng").value = lng.toFixed(5);
  movePin();
  find("description").focus({ preventScroll: true });
});

find("form").onsubmit = async event => {
  event.preventDefault();
  const created = await change("/api/emergencies", {
    description: find("description").value,
    priority: Number(find("priority").value),
    lat: Number(find("lat").value),
    lng: Number(find("lng").value)
  });
  if (created) find("description").value = "";
};

find("random").onclick = () => change("/api/emergencies/random");

repeat(refresh, 1000);
