export type DocumentStatus = "Uploaded" | "Processing" | "Completed" | "Failed";

export interface DocumentDto {
  id: string;
  title: string;
  fileName: string;
  contentType: string;
  fileSize: number;
  summary: string | null;
  status: DocumentStatus;
  uploadedAt: string;
  updatedAt: string | null;
  folderId: string | null;
}

export interface FolderDto {
  id: string;
  name: string;
  description: string | null;
  createdAt: string;
  documentCount: number;
}

export interface DocumentContentDto {
  content: string | null;
}

export interface TagDto {
  id: string;
  name: string;
}

export interface UpdateDocumentDto {
  title?: string;
}
