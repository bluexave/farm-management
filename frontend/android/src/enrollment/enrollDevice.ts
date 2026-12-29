import {workerDevice} from './deviceModules';

/** Returns a message for the user when enrollment is refused, or null on success. */
export async function enrollDevice(api: string, code: string): Promise<string | null> {
  const publicKey = await workerDevice.getPublicKey();
  const signature = await workerDevice.sign(`sylvalens-enrollment-v1:${code}`);
  const response = await fetch(`${api}/api/auth/worker/enroll`, {
    method: 'POST',
    headers: {'Content-Type': 'application/json'},
    body: JSON.stringify({code, publicKey, signature}),
  });
  if (response.status === 423) {
    const fingerprint = await workerDevice.fingerprint();
    return `Device blocked. Contact admin to unblock.\nFingerprint: ${fingerprint}`;
  }
  if (response.status === 401) {
    return 'Enrollment failed. Check the code or contact admin for a new code.';
  }
  if (!response.ok) {
    return 'Enrollment failed. Contact admin before retrying.';
  }
  const result: {deviceKeyId?: unknown} = await response.json();
  if (typeof result.deviceKeyId !== 'number' || !Number.isInteger(result.deviceKeyId) || result.deviceKeyId <= 0) {
    throw new Error('Invalid enrollment response');
  }
  await workerDevice.saveEnrollment(result.deviceKeyId);
  return null;
}
