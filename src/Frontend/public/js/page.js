export const find = id => document.getElementById(id);

export function add(parent, tag, className, text) {
  const element = document.createElement(tag);
  element.className = className;
  element.textContent = text;
  parent.append(element);
  return element;
}

export function addButton(parent, text, className, onClick) {
  const button = add(parent, "button", className, text);
  button.onclick = onClick;
  return button;
}

export function fillTable(table, rows) {
  table.replaceChildren();
  for (const values of rows) {
    const row = table.insertRow();
    for (const value of values) row.insertCell().textContent = value;
  }
}

export const seconds = value => value === null ? "-" : `${value} s`;
