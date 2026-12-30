import { useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import { useSession } from '../services/session';

export function useRequiredSession() {
  const session = useSession();
  const navigate = useNavigate();

  useEffect(() => {
    if (!session.sessionId) navigate('/');
  }, [navigate, session.sessionId]);

  return session;
}
