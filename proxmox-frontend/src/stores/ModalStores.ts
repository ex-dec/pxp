import type { StateCreator } from "zustand";
import type { ModalMap } from "@/components/modal/ModalType";

type ModalState = {
  open: boolean;
  modal: keyof ModalMap | null;
  props: ModalMap[keyof ModalMap] | null;
};

const initialModalState: ModalState = {
  open: false,
  modal: null,
  props: null
};

export interface ModalSlice {
  modal: ModalState;
  modalStack: ModalState[];
  openModal: <K extends keyof ModalMap>(modal: K, props: ModalMap[K]) => void;
  closeModal: () => void;
  goBack: () => void;
}

export const createModalSlice: StateCreator<ModalSlice, [], [], ModalSlice> = (set, get) => ({
  modal: initialModalState,
  modalStack: [],

  openModal: (modal, props) => {
    const current = get().modal;

    // Push current modal to stack if one is already open (nested modals)
    if (current.open && current.modal) {
      set((state) => ({ modalStack: [...state.modalStack, current] }));
    }

    set({
      modal: { open: true, modal, props }
    });
  },

  closeModal: () => {
    const stack = get().modalStack;

    if (stack.length > 0) {
      const previous = stack[stack.length - 1];
      set({ modal: previous, modalStack: stack.slice(0, -1) });
    } else {
      set({ modal: initialModalState });
    }
  },

  goBack: () => {
    get().closeModal();
  }
});
