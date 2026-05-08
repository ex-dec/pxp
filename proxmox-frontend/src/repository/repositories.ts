import { authRepository } from "./auth/authRepository";
import { serverRepository } from "./server/serverRepository";
import { userRepository } from "./user/userRepository";

export const repositories = {
  auth: authRepository,
  server: serverRepository,
  user: userRepository
} as const;

export type Repositories = typeof repositories;
