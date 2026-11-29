import {
  statusColor,
  formatFileSize,
  formatDate,
  summaryOrPlaceholder,
  describeApiError,
  resolveMimeType,
} from "../src/logic/documentDisplay";

describe("statusColor", () => {
  it("returns green for Completed", () => {
    expect(statusColor("Completed")).toBe("#2e7d32");
  });

  it("returns red for Failed", () => {
    expect(statusColor("Failed")).toBe("#c62828");
  });

  it("returns grey for Processing", () => {
    expect(statusColor("Processing")).toBe("#757575");
  });
});

describe("formatFileSize", () => {
  it("formats bytes under 1024 as B", () => {
    expect(formatFileSize(500)).toBe("500 B");
  });

  it("formats kilobytes", () => {
    expect(formatFileSize(2048)).toBe("2.0 KB");
  });

  it("formats megabytes", () => {
    expect(formatFileSize(5 * 1024 * 1024)).toBe("5.0 MB");
  });

  it("handles negative input", () => {
    expect(formatFileSize(-1)).toBe("0 B");
  });
});

describe("formatDate", () => {
  it("returns the original string for invalid dates", () => {
    expect(formatDate("not-a-date")).toBe("not-a-date");
  });

  it("formats a valid ISO date", () => {
    expect(formatDate("2026-01-01T00:00:00Z")).not.toBe("2026-01-01T00:00:00Z");
  });
});

describe("summaryOrPlaceholder", () => {
  it("returns placeholder for null summary", () => {
    expect(summaryOrPlaceholder(null)).toBe(
      "Noch keine Zusammenfassung verfügbar"
    );
  });

  it("returns placeholder for empty/whitespace summary", () => {
    expect(summaryOrPlaceholder("   ")).toBe(
      "Noch keine Zusammenfassung verfügbar"
    );
  });

  it("returns the summary when present", () => {
    expect(summaryOrPlaceholder("Eine Zusammenfassung")).toBe(
      "Eine Zusammenfassung"
    );
  });
});

describe("describeApiError", () => {
  it("maps network failures to a friendly message", () => {
    expect(describeApiError(new Error("Network request failed"))).toContain(
      "Keine Verbindung"
    );
  });

  it("passes through other error messages", () => {
    expect(describeApiError(new Error("Server antwortete mit Status 500"))).toBe(
      "Server antwortete mit Status 500"
    );
  });

  it("handles non-Error values", () => {
    expect(describeApiError("oops")).toBe("Unbekannter Fehler.");
  });
});

describe("resolveMimeType", () => {
  it("returns the given mime type when present", () => {
    expect(resolveMimeType("application/pdf")).toBe("application/pdf");
  });

  it("falls back to octet-stream for null", () => {
    expect(resolveMimeType(null)).toBe("application/octet-stream");
  });

  it("falls back to octet-stream for undefined", () => {
    expect(resolveMimeType(undefined)).toBe("application/octet-stream");
  });

  it("falls back to octet-stream for empty string", () => {
    expect(resolveMimeType("")).toBe("application/octet-stream");
  });
});
