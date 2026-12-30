import { useCallback, useEffect, useState } from 'react';
import { Message, useToaster } from 'rsuite';
import { errorText } from '../../api/axiosClient';

/** Runs an action and reports the outcome in a toast. */
export function useAction() {
  const toaster = useToaster();
  return useCallback(async (action: () => Promise<unknown>, success?: string) => {
    const show = (type: 'success' | 'error', text: string) =>
      toaster.push(<Message type={type} showIcon closable>{text}</Message>, { duration: 5000 });
    try {
      await action();
      if (success) show('success', success);
      return true;
    } catch (e) {
      show('error', errorText(e));
      return false;
    }
  }, [toaster]);
}

export function useLoad<T>(load: () => Promise<T>, deps: unknown[]) {
  const [data, setData] = useState<T>();
  const [loading, setLoading] = useState(true);
  const [version, setVersion] = useState(0);
  const run = useAction();
  useEffect(() => {
    let live = true; // ignore responses that arrive after the inputs changed
    setLoading(true);
    void run(async () => { const result = await load(); if (live) setData(result); })
      .then(() => { if (live) setLoading(false); });
    return () => { live = false; };
  }, [...deps, version]);
  return { data, loading, reload: () => setVersion((v) => v + 1) };
}
