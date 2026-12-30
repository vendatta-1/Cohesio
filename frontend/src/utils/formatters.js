export function shortId(guid) {
  if (!guid) return '—';
  return String(guid).slice(0, 8);
}

export function formatUtc(iso) {
  if (!iso) return '—';
  const d = new Date(iso);
  if (Number.isNaN(d.getTime())) return String(iso);
  return d.toLocaleString(undefined, {
    year: 'numeric',
    month: 'short',
    day: '2-digit',
    hour: '2-digit',
    minute: '2-digit',
  });
}

export function decodeJwtPayload(token) {
  if (!token || typeof token !== 'string') return null;
  try {
    const parts = token.split('.');
    if (parts.length !== 3) return null;
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/');
    const json = decodeURIComponent(
      atob(base64)
        .split('')
        .map((c) => '%' + ('00' + c.charCodeAt(0).toString(16)).slice(-2))
        .join('')
    );
    return JSON.parse(json);
  } catch {
    return null;
  }
}

export function parseUserAgent(ua) {
  if (!ua) return 'Unknown client';
  const browser = /Edg\//.test(ua)
    ? 'Edge'
    : /Chrome\//.test(ua)
      ? 'Chrome'
      : /Firefox\//.test(ua)
        ? 'Firefox'
        : /Safari\//.test(ua)
          ? 'Safari'
          : /Postman/.test(ua)
            ? 'Postman'
            : /curl/i.test(ua)
              ? 'cURL'
              : 'HTTP Client';
  const os = /Windows/.test(ua)
    ? 'Windows'
    : /Mac OS X/.test(ua)
      ? 'macOS'
      : /Linux/.test(ua)
        ? 'Linux'
        : /Android/.test(ua)
          ? 'Android'
          : /iPhone|iPad/.test(ua)
            ? 'iOS'
            : '';
  return os ? `${browser} on ${os}` : browser;
}

export function evaluatePasswordStrength(password, context) {
  const minLen = context === 'platform' ? 12 : context === 'tenant' ? 10 : 8;
  const requireSpecial = context !== 'academy';

  const checks = [
    { label: `At least ${minLen} characters`, ok: password.length >= minLen },
    { label: 'Uppercase letter', ok: /[A-Z]/.test(password) },
    { label: 'Lowercase letter', ok: /[a-z]/.test(password) },
    { label: 'Digit (0–9)', ok: /\d/.test(password) },
  ];
  if (requireSpecial) {
    checks.push({ label: 'Special character', ok: /[^A-Za-z0-9]/.test(password) });
  }

  const passed = checks.filter((c) => c.ok).length;
  const pct = Math.round((passed / checks.length) * 100);
  return { checks, passed, total: checks.length, pct, valid: passed === checks.length };
}
