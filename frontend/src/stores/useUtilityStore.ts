import { create } from 'zustand';
export const useUtilityStore = create<{ billStatus: string | null; setBillStatus: (s: string | null) => void }>()((set) => ({
  billStatus: null, setBillStatus: (billStatus) => set({ billStatus }),
}));
