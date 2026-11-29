// SDK 58 hat expo-file-system neu gebaut (File/Directory-Klassen); die alte,
// hier benötigte uploadAsync/FileSystemUploadType-API liegt jetzt unter
// dem "/legacy"-Unterpfad.
import * as FileSystem from "expo-file-system/legacy";
import { API_BASE_URL } from "../config/config";
import { DocumentDto, DocumentContentDto } from "../types/dtos";
import { handleResponse } from "./http";

export async function fetchDocuments(): Promise<DocumentDto[]> {
  const response = await fetch(`${API_BASE_URL}/documents`);
  return handleResponse<DocumentDto[]>(response);
}

export async function fetchDocumentsByFolder(
  folderId: string
): Promise<DocumentDto[]> {
  const response = await fetch(`${API_BASE_URL}/folders/${folderId}/documents`);
  return handleResponse<DocumentDto[]>(response);
}

export async function searchDocuments(query: string): Promise<DocumentDto[]> {
  const response = await fetch(
    `${API_BASE_URL}/documents/search?q=${encodeURIComponent(query)}`
  );
  return handleResponse<DocumentDto[]>(response);
}

export async function fetchDocument(id: string): Promise<DocumentDto> {
  const response = await fetch(`${API_BASE_URL}/documents/${id}`);
  return handleResponse<DocumentDto>(response);
}

export async function fetchDocumentContent(
  id: string
): Promise<DocumentContentDto> {
  const response = await fetch(`${API_BASE_URL}/documents/${id}/content`);
  return handleResponse<DocumentContentDto>(response);
}

export async function uploadDocument(
  fileUri: string,
  fileName: string,
  mimeType: string,
  title: string = fileName,
  folderId?: string
): Promise<DocumentDto> {
  // FileSystem.uploadAsync statt fetch+FormData: unter Expo SDK 58 (New
  // Architecture) wirft das klassische { uri, name, type }-Objekt in
  // FormData.append den Fehler "Unsupported FormData part implementation".
  // uploadAsync liest die Datei nativ und baut den multipart-Body selbst.
  // Der Server (UploadDocumentRequest) erwartet die Felder "File" und
  // "Title" (Title ist Pflicht, min. 1 Zeichen); "FolderId" wird nur
  // mitgeschickt, wenn ein Ordner ausgewählt wurde.
  const result = await FileSystem.uploadAsync(
    `${API_BASE_URL}/documents`,
    fileUri,
    {
      httpMethod: "POST",
      uploadType: FileSystem.FileSystemUploadType.MULTIPART,
      fieldName: "File",
      mimeType,
      parameters: folderId ? { Title: title, FolderId: folderId } : { Title: title },
    }
  );

  if (result.status < 200 || result.status >= 300) {
    throw new Error(`Server antwortete mit Status ${result.status}`);
  }
  return JSON.parse(result.body) as DocumentDto;
}

export async function deleteDocument(id: string): Promise<void> {
  const response = await fetch(`${API_BASE_URL}/documents/${id}`, {
    method: "DELETE",
  });
  return handleResponse<void>(response);
}
