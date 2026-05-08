export interface ServerCreateRequest {
  name: string;
  cores: number;
  ram: number;
  disk: number;
  ciUser: string;
  ciPassword?: string;
  networkType: string;
  ipAddress?: string;
  gateway?: string;
}
