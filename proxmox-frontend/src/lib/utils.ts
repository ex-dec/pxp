import { clsx, type ClassValue } from "clsx";
import { twMerge } from "tailwind-merge";

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

export const toAbsoluteUrl = (pathname: string): string => {
  const baseUrl = import.meta.env.BASE_URL;
  if (baseUrl && baseUrl !== "/") {
    return import.meta.env.BASE_URL + pathname;
  }
  return pathname;
};
