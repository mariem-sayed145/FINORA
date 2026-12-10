let listeners = [];
let counter = 0;

export function notifyError(message) {
  const item = { id: ++counter, message, tone: 'error' };
  listeners.forEach((fn) => fn(item));
}

export function notifySuccess(message) {
  const item = { id: ++counter, message, tone: 'success' };
  listeners.forEach((fn) => fn(item));
}

export function subscribeToasts(fn) {
  listeners.push(fn);
  return () => {
    listeners = listeners.filter((x) => x !== fn);
  };
}
