import { get, repeat } from "./api.js";
import { add, fillTable, find, seconds } from "./page.js";

async function refresh() {
  const totals = await get("/api/statistics");
  const priorities = await get("/api/statistics/priorities");
  const vehicles = await get("/api/statistics/vehicles");

  const system = await get("/api/statistics/system");

  find("totals").replaceChildren();
  find("system").replaceChildren();
  addTotal("Total", totals.total);
  addTotal("Waiting", totals.waiting);
  addTotal("Running", totals.running);
  addTotal("Done", totals.done);
  addTotal("Cancelled", totals.cancelled);
  addTotal("Average response", seconds(totals.averageResponseSeconds));

  addTotal("Requests", system.requests, "system");
  addTotal("Simulated seconds", system.simulatedSeconds, "system");
  addTotal("Failed logins", system.failedLogins, "system");

  fillTable(find("priorities"), priorities.map(p => [p.priority, p.emergencies, seconds(p.averageResponseSeconds)]));
  fillTable(find("vehicles"), vehicles.map(v => [v.name, v.missions, seconds(v.averageResponseSeconds)]));
}

function addTotal(name, value, list = "totals") {
  const box = add(find(list), "div", "", "");
  add(box, "dt", "", name);
  add(box, "dd", "", value);
}

repeat(refresh, 5000);
