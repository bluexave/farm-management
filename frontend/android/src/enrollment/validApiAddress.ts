export function validApiAddress(value: string): boolean {
  const match = /^https:\/\/([a-z0-9.-]+)(?::([0-9]{1,5}))?\/?$/i.exec(value);
  if (!match || (match[2] && Number(match[2]) > 65535)) return false;
  return match[1].split('.').every(label =>
    /^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/i.test(label) && label.length <= 63,
  );
}
