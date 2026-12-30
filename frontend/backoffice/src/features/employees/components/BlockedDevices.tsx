import React, { useEffect, useState } from 'react';
import axios from 'axios';
import { API_BASE_URL } from '../../../services/configuration';
import { getSessionId, useSession } from '../../../services/session';

export function BlockedDevices() {
  const [devices, setDevices] = useState<string[]>([]);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);
  const { sessionId } = useSession();

  useEffect(() => {
    if (!sessionId) return;
    let active = true;
    setDevices([]);
    async function load() {
      setLoading(true);
      setError('');
      try {
        const response = await axios.get<string[]>(`${API_BASE_URL}/auth/worker/blocked`, {
          headers: { 'X-Session-Id': sessionId },
        });
        if (active && getSessionId() === sessionId) setDevices(response.data);
      } catch {
        if (active && getSessionId() === sessionId) setError('Could not load blocked devices. Check your admin session and connection.');
      } finally {
        if (active && getSessionId() === sessionId) setLoading(false);
      }
    }
    void load();
    return () => { active = false; };
  }, [sessionId]);

  async function unblock(fingerprint: string) {
    if (!sessionId) return;
    setError('');
    try {
      await axios.delete(`${API_BASE_URL}/auth/worker/blocked/${fingerprint}`, {
        headers: { 'X-Session-Id': sessionId },
      });
      if (getSessionId() === sessionId) setDevices(current => current.filter(device => device !== fingerprint));
    } catch {
      if (getSessionId() === sessionId) setError('Could not unblock this device. Check your admin session and connection.');
    }
  }

  return (
    <section>
      <h2>Blocked enrollment devices</h2>
      <p>Match the fingerprint shown on the worker's phone before unblocking.</p>
      {error && <p role="alert">{error}</p>}
      {loading ? <p>Loading blocked devices...</p> : devices.length === 0 ? <p>No blocked devices.</p> : (
        <ul>{devices.map(device => (
          <li key={device}><code>{device}</code> <button onClick={() => void unblock(device)}>Unblock</button></li>
        ))}</ul>
      )}
    </section>
  );
}
