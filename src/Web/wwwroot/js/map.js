const hospital = [48.3031, 14.3055];
const city = [[48.26, 14.24], [48.33, 14.34]];

const map = L.map("map").fitBounds(city);
L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
  maxZoom: 19,
  attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors, routes by <a href="https://project-osrm.org">OSRM</a>'
}).addTo(map);
L.rectangle(city, { color: "#18232f", weight: 2, dashArray: "6 6", fill: false, interactive: false }).addTo(map);

map.on("zoomstart", () => map.getContainer().classList.add("zooming"));
map.on("zoomend", () => setTimeout(() => map.getContainer().classList.remove("zooming"), 100));

const emergencyLayer = L.layerGroup().addTo(map);
const roadLayer = L.layerGroup().addTo(map);
const ambulances = {};

addMarker(hospital, "hospital", "H", 28).addTo(map);
const pin = addMarker([0, 0], "pin", "", 26).addTo(map);

function addMarker(place, className, text, size) {
  const icon = L.divIcon({ className, html: String(text), iconSize: [size, size] });
  return L.marker(place, { icon, interactive: false, keyboard: false });
}

export function onMapClick(action) {
  map.on("click", event => action(event.latlng.lat, event.latlng.lng));
}

export function showPin(lat, lng) {
  pin.setLatLng([lat, lng]);
}

export function showVehicles(vehicles) {
  roadLayer.clearLayers();
  for (const v of vehicles) {
    const place = [v.position.lat, v.position.lng];
    if (!ambulances[v.id]) {
      addMarker([v.station.lat, v.station.lng], "station", "", 30).addTo(map);
      ambulances[v.id] = addMarker(place, "ambulance", v.id, 24).setZIndexOffset(1000).addTo(map);
    }
    ambulances[v.id].setLatLng(place);
    ambulances[v.id].getElement().classList.toggle("busy", !v.isFree);

    const road = [v.position, ...v.route.slice(v.routeStep)].map(p => [p.lat, p.lng]);
    if (!v.isFree) L.polyline(road, { color: "#c0271d", weight: 4, opacity: .7, interactive: false }).addTo(roadLayer);
  }
}

export function showEmergencies(emergencies, selectedId) {
  emergencyLayer.clearLayers();
  for (const e of emergencies) {
    const className = `number p${e.priority}${e.id === selectedId ? " selected" : ""}`;
    addMarker([e.place.lat, e.place.lng], className, e.id, 28).addTo(emergencyLayer);
  }
}
