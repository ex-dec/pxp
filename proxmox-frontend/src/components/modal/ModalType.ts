/**
 * Central modal type registry.
 * Add new modal keys and their props here to enable type-safe openModal() calls.
 */
export interface ModalMap {
  CreateUser: {
    title?: string;
  };
  CreateServer: {
    title?: string;
  };
  UpdateServer: {
    title?: string;
    server: {
      id: string;
      cores: number;
      ram: number;
      diskSize: number;
    };
  };
  DeleteServer: {
    title?: string;
    server: {
      id: string;
      name: string;
    };
  };
  ResetVmPassword: {
    title?: string;
    server: {
      id: string;
      name: string;
      defaultUsername?: string;
    };
  };
}
