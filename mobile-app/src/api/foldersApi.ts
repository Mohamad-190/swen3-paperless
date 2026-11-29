import { API_BASE_URL } from "../config/config";
import { FolderDto } from "../types/dtos";
import { handleResponse } from "./http";

export async function fetchFolders(): Promise<FolderDto[]> {
  const response = await fetch(`${API_BASE_URL}/folders`);
  return handleResponse<FolderDto[]>(response);
}

export async function createFolder(
  name: string,
  description?: string
): Promise<FolderDto> {
  const response = await fetch(`${API_BASE_URL}/folders`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ name, description }),
  });
  return handleResponse<FolderDto>(response);
}
