import type { CreateGameResponse, GameDto, VariantDto } from "./types";

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  const res = await fetch(path, init);
  if (res.status === 404) {
    throw new Error("Game not found.");
  }
  if (!res.ok) {
    throw new Error(`Request failed (${res.status}).`);
  }
  return (await res.json()) as T;
}

export function getVariants(): Promise<VariantDto[]> {
  return request<VariantDto[]>("/api/variants");
}

export function createGame(variant: string): Promise<CreateGameResponse> {
  return request<CreateGameResponse>("/api/games", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ variant }),
  });
}

export function getGame(id: string): Promise<GameDto> {
  return request<GameDto>(`/api/games/${id}`);
}
