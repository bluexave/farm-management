export const API_BASE_URL =
  process.env.REACT_APP_API_BASE_URL ||
  (window.location.protocol === 'https:' ? `${window.location.origin}/api` : 'http://localhost:5266/api');

export function publicApiAddress(): string | null {
  const configured = process.env.REACT_APP_PUBLIC_API_BASE_URL ||
    (window.location.protocol === 'https:' ? window.location.origin : '');
  try {
    const url = new URL(configured);
    if (url.protocol !== 'https:' || url.username || url.password || url.search || url.hash || url.pathname !== '/') return null;
    if (!url.hostname.split('.').every(label =>
      /^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/i.test(label) && label.length <= 63
    )) return null;
    return url.toString().replace(/\/$/, '');
  } catch {
    return null;
  }
}
