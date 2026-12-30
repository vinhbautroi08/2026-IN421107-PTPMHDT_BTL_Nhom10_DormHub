import { create } from 'zustand';
import { gatePassApi } from '../api/gatePassApi';
import type { ScanResult } from '../types';
interface GateState { direction: 'In' | 'Out'; last: ScanResult | null; setDirection: (d: 'In' | 'Out') => void; scan: (token: string) => Promise<ScanResult> }
export const useGateStore = create<GateState>()((set, get) => ({
  direction: 'In', last: null,
  setDirection: (direction) => set({ direction }),
  scan: async (token) => {
    set({ last: null });
    const last = await gatePassApi.scan({ token, direction: get().direction });
    set({ last });
    return last;
  },
}));
