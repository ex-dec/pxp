import {
  createUseOne,
  createUseMutationCreateUpdate,
  createInvalidation
} from "@sindika/query-toolkit";
import { repositories } from "@/repository/repositories";

export const useOne = createUseOne(repositories);
export const { useCreate, useUpdate, useDelete } = createUseMutationCreateUpdate(repositories);
export const useInvalidation = createInvalidation(repositories);
