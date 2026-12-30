import { create } from 'zustand';
export const useContractStore = create<{ status: string | null; setStatus: (s: string | null) => void }>()((set) => ({
  status: 'Active', setStatus: (status) => set({ status }),
}));
