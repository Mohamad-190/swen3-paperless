import { DocumentStatus } from "../types/dtos";

export function statusColor(status: DocumentStatus): string {
  switch (status) {
    case "Completed":
      return "#2e7d32";
    case "Processing":
      return "#757575";
    case "Uploaded":
      return "#1565c0";
    case "Failed":
      return "#c62828";
  }
}

export function formatFileSize(bytes: number): string {
  if (bytes < 0 || Number.isNaN(bytes)) {
    return "0 B";
  }
  if (bytes < 1024) {
    return `${bytes} B`;
  }
  const units = ["KB", "MB", "GB", "TB"];
  let value = bytes;
  let unitIndex = -1;
  do {
    value /= 1024;
    unitIndex++;
  } while (value >= 1024 && unitIndex < units.length - 1);
  return `${value.toFixed(value < 10 ? 1 : 0)} ${units[unitIndex]}`;
}

export function formatDate(iso: string): string {
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) {
    return iso;
  }
  return date.toLocaleString();
}

export function summaryOrPlaceholder(summary: string | null): string {
  return summary && summary.trim().length > 0
    ? summary
    : "Noch keine Zusammenfassung verfügbar";
}

export function resolveMimeType(mimeType: string | null | undefined): string {
  return mimeType && mimeType.trim().length > 0
    ? mimeType
    : "application/octet-stream";
}

export function describeApiError(error: unknown): string {
  if (error instanceof Error) {
    if (error.message.includes("Network request failed")) {
      return "Keine Verbindung zum Server. Prüfe WLAN und Server-IP in config.ts.";
    }
    return error.message;
  }
  return "Unbekannter Fehler.";
}
