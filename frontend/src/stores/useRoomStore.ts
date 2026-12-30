import { create } from 'zustand';
import { roomApi } from '../api/roomApi';
import type { Building } from '../types';
export const useRoomStore = create<{ buildings: Building[]; loadBuildings: () => Promise<void> }>()((set) => ({
  buildings: [], loadBuildings: async () => set({ buildings: await roomApi.buildings() }),
}));
