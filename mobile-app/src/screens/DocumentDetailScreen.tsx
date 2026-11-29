import React, { useCallback, useEffect, useState } from "react";
import {
  ActivityIndicator,
  Alert,
  ScrollView,
  StyleSheet,
  Text,
  TouchableOpacity,
  View,
} from "react-native";
import { NativeStackScreenProps } from "@react-navigation/native-stack";
import { RootStackParamList } from "../navigation/types";
import { DocumentDto } from "../types/dtos";
import {
  deleteDocument,
  fetchDocument,
  fetchDocumentContent,
} from "../api/documentsApi";
import {
  describeApiError,
  formatDate,
  formatFileSize,
  statusColor,
  summaryOrPlaceholder,
} from "../logic/documentDisplay";

type Props = NativeStackScreenProps<RootStackParamList, "DocumentDetail">;

export default function DocumentDetailScreen({ route, navigation }: Props) {
  const { documentId } = route.params;

  const [document, setDocument] = useState<DocumentDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [content, setContent] = useState<string | null>(null);
  const [contentLoading, setContentLoading] = useState(false);
  const [contentError, setContentError] = useState<string | null>(null);

  const [deleting, setDeleting] = useState(false);

  useEffect(() => {
    fetchDocument(documentId)
      .then(setDocument)
      .catch((err) => setError(describeApiError(err)))
      .finally(() => setLoading(false));
  }, [documentId]);

  const onLoadContent = useCallback(async () => {
    setContentLoading(true);
    setContentError(null);
    try {
      const result = await fetchDocumentContent(documentId);
      setContent(result.content);
    } catch (err) {
      setContentError(describeApiError(err));
    } finally {
      setContentLoading(false);
    }
  }, [documentId]);

  const onDelete = useCallback(() => {
    Alert.alert(
      "Dokument löschen",
      "Möchtest du dieses Dokument wirklich löschen?",
      [
        { text: "Abbrechen", style: "cancel" },
        {
          text: "Löschen",
          style: "destructive",
          onPress: async () => {
            setDeleting(true);
            try {
              await deleteDocument(documentId);
              navigation.goBack();
            } catch (err) {
              Alert.alert("Löschen fehlgeschlagen", describeApiError(err));
              setDeleting(false);
            }
          },
        },
      ]
    );
  }, [documentId, navigation]);

  if (loading) {
    return (
      <View style={styles.center}>
        <ActivityIndicator />
      </View>
    );
  }

  if (error || !document) {
    return (
      <View style={styles.center}>
        <Text style={styles.errorText}>
          {error ?? "Dokument nicht gefunden."}
        </Text>
      </View>
    );
  }

  return (
    <ScrollView style={styles.container} contentContainerStyle={styles.content}>
      <Text style={styles.title}>{document.title}</Text>

      <View
        style={[styles.badge, { backgroundColor: statusColor(document.status) }]}
      >
        <Text style={styles.badgeText}>{document.status}</Text>
      </View>

      <View style={styles.field}>
        <Text style={styles.label}>Dateiname</Text>
        <Text style={styles.value}>{document.fileName}</Text>
      </View>

      <View style={styles.field}>
        <Text style={styles.label}>Typ</Text>
        <Text style={styles.value}>{document.contentType}</Text>
      </View>

      <View style={styles.field}>
        <Text style={styles.label}>Größe</Text>
        <Text style={styles.value}>{formatFileSize(document.fileSize)}</Text>
      </View>

      <View style={styles.field}>
        <Text style={styles.label}>Hochgeladen am</Text>
        <Text style={styles.value}>{formatDate(document.uploadedAt)}</Text>
      </View>

      {document.updatedAt && (
        <View style={styles.field}>
          <Text style={styles.label}>Aktualisiert am</Text>
          <Text style={styles.value}>{formatDate(document.updatedAt)}</Text>
        </View>
      )}

      <View style={styles.field}>
        <Text style={styles.label}>Zusammenfassung</Text>
        <Text style={styles.value}>
          {summaryOrPlaceholder(document.summary)}
        </Text>
      </View>

      <View style={styles.field}>
        <Text style={styles.label}>Volltext (OCR)</Text>
        {content === null ? (
          <TouchableOpacity
            style={styles.secondaryButton}
            onPress={onLoadContent}
            disabled={contentLoading}
          >
            {contentLoading ? (
              <ActivityIndicator />
            ) : (
              <Text style={styles.secondaryButtonText}>Volltext laden</Text>
            )}
          </TouchableOpacity>
        ) : (
          <Text style={styles.value}>
            {content.trim().length > 0 ? content : "Kein Volltext verfügbar."}
          </Text>
        )}
        {contentError && <Text style={styles.errorText}>{contentError}</Text>}
      </View>

      <TouchableOpacity
        style={styles.deleteButton}
        onPress={onDelete}
        disabled={deleting}
      >
        {deleting ? (
          <ActivityIndicator color="#fff" />
        ) : (
          <Text style={styles.deleteButtonText}>Dokument löschen</Text>
        )}
      </TouchableOpacity>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  content: {
    padding: 16,
  },
  center: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    padding: 24,
  },
  title: {
    fontSize: 20,
    fontWeight: "700",
    marginBottom: 8,
  },
  badge: {
    alignSelf: "flex-start",
    paddingHorizontal: 10,
    paddingVertical: 4,
    borderRadius: 12,
    marginBottom: 16,
  },
  badgeText: {
    color: "#fff",
    fontSize: 12,
    fontWeight: "600",
  },
  field: {
    marginBottom: 16,
  },
  label: {
    fontSize: 12,
    color: "#888",
    marginBottom: 4,
    textTransform: "uppercase",
  },
  value: {
    fontSize: 15,
    color: "#222",
  },
  errorText: {
    color: "#c62828",
  },
  secondaryButton: {
    alignSelf: "flex-start",
    backgroundColor: "#e3f2fd",
    paddingHorizontal: 14,
    paddingVertical: 8,
    borderRadius: 8,
  },
  secondaryButtonText: {
    color: "#1565c0",
    fontWeight: "600",
  },
  deleteButton: {
    marginTop: 8,
    backgroundColor: "#c62828",
    paddingVertical: 12,
    borderRadius: 8,
    alignItems: "center",
  },
  deleteButtonText: {
    color: "#fff",
    fontWeight: "600",
  },
});
