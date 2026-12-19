const noAnswer = "The server does not answer.";

export function showMessage(text) {
  document.getElementById("message").textContent = text;
}

export async function get(url) {
  const response = await fetch(url);
  if (!response.ok) throw new Error(`${url} answered ${response.status}`);
  return response.json();
}

export async function post(url, data) {
  try {
    const response = await fetch(url, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: data ? JSON.stringify(data) : null
    });
    const problem = response.ok ? null : await response.json();
    const reasons = Object.values(problem?.errors ?? {}).flat().join(" ");
    showMessage(problem ? problem.detail ?? reasons : "");
    return response.ok;
  } catch {
    showMessage(noAnswer);
    return false;
  }
}

export async function repeat(refresh, milliseconds) {
  while (true) {
    try {
      await refresh();
      if (document.getElementById("message").textContent === noAnswer) showMessage("");
    } catch (error) {
      console.warn(error);
      showMessage(noAnswer);
    }
    await new Promise(done => setTimeout(done, milliseconds));
  }
}
