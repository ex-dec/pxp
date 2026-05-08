export interface ServerResponse {
  id: string;
  name: string;
  ipAddress: string;
  status: string;
  ram: number;
  cpuCores: number;
  diskSize: number;
  proxmoxVmid: number;
}
