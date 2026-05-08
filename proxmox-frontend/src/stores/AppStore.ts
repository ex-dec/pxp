import { create } from "zustand";
import { createModalSlice } from "./ModalStores";
import type { ModalSlice } from "./ModalStores";
import { createSelectors } from "./CreateSelectors";

type AppStore = ModalSlice;

const useAppStoreBase = create<AppStore>()((...a) => ({
  ...createModalSlice(...a)
}));

export const useAppStore = useAppStoreBase;
export const useAppStoreSelector = createSelectors(useAppStoreBase);
