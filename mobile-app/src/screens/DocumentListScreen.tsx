import React, { useCallback, useEffect, useState } from "react";
import {
  Alert,
  FlatList,
  RefreshControl,
  StyleSheet,
  Text,
  TextInput,
  View,
} from "react-native";
import * as DocumentPicker from "expo-document-picker";
import { useFocusEffect } from "@react-navigation/native";
import { NativeStackScreenProps } from "@react-navigation/native-stack";
import { DocumentDto, FolderDto } from "../types/dtos";
import {
  fetchDocuments,
  fetchDocumentsByFolder,
  searchDocuments,
  uploadDocument,
} from "../api/documentsApi";
import { createFolder, fetchFolders } from "../api/foldersApi";
import { describeApiError, resolveMimeType } from "../logic/documentDisplay";
import DocumentListItem from "../components/DocumentListItem";
import FloatingActionButton from "../components/FloatingActionButton";
import FolderChips from "../components/FolderChips";
import FolderPickerModal from "../components/FolderPickerModal";
import { RootStackParamList } from "../navigation/types";

type Props = NativeStackScreenProps<RootStackParamList, "DocumentList">;

export default function DocumentListScreen({ navigation }: Props) {
  const [documents, setDocuments] = useState<DocumentDto[]>([]);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [query, setQuery] = useState("");
  const [folders, setFolders] = useState<FolderDto[]>([]);
  const [selectedFolderId, setSelectedFolderId] = useState<string | null>(
    null
  );

  const [pendingAsset, setPendingAsset] = useState<
    DocumentPicker.DocumentPickerAsset | null
  >(null);
  const [creatingFolder, setCreatingFolder] = useState(false);

  const load = useCallback(
    async (searchQuery: string, folderId: string | null) => {
      try {
        setError(null);
        const trimmed = searchQuery.trim();
        const data =
          trimmed.length > 0
            ? await searchDocuments(trimmed)
            : folderId
            ? await fetchDocumentsByFolder(folderId)
            : await fetchDocuments();
        setDocuments(data);
      } catch (err) {
        setError(describeApiError(err));
      }
    },
    []
  );

  const loadFolders = useCallback(async () => {
    try {
      const data = await fetchFolders();
      setFolders(data);
    } catch (err) {
      setError(describeApiError(err));
    }
  }, []);

  useEffect(() => {
    const timeout = setTimeout(() => {
      load(query, selectedFolderId).finally(() => setLoading(false));
    }, query.trim().length > 0 ? 300 : 0);
    return () => clearTimeout(timeout);
  }, [load, query, selectedFolderId]);

  useFocusEffect(
    useCallback(() => {
      load(query, selectedFolderId);
      loadFolders();
    }, [load, loadFolders, query, selectedFolderId])
  );

  const onRefresh = useCallback(async () => {
    setRefreshing(true);
    await Promise.all([load(query, selectedFolderId), loadFolders()]);
    setRefreshing(false);
  }, [load, loadFolders, query, selectedFolderId]);

  const onSelectFolder = useCallback((folderId: string | null) => {
    setSelectedFolderId(folderId);
    setQuery("");
  }, []);

  const onPickFile = useCallback(async () => {
    const result = await DocumentPicker.getDocumentAsync({
      copyToCacheDirectory: true,
    });
    if (result.canceled || result.assets.length === 0) {
      return;
    }
    setPendingAsset(result.assets[0]);
  }, []);

  const onUploadToFolder = useCallback(
    async (folderId: string | null) => {
      const asset = pendingAsset;
      if (!asset) {
        return;
      }
      setPendingAsset(null);
      setUploading(true);
      try {
        setError(null);
        await uploadDocument(
          asset.uri,
          asset.name,
          resolveMimeType(asset.mimeType),
          asset.name,
          folderId ?? undefined
        );
        await Promise.all([load(query, selectedFolderId), loadFolders()]);
      } catch (err) {
        Alert.alert("Upload fehlgeschlagen", describeApiError(err));
      } finally {
        setUploading(false);
      }
    },
    [load, loadFolders, pendingAsset, query, selectedFolderId]
  );

  const onCreateFolder = useCallback(
    async (name: string) => {
      setCreatingFolder(true);
      try {
        await createFolder(name);
        await loadFolders();
      } catch (err) {
        Alert.alert("Ordner konnte nicht angelegt werden", describeApiError(err));
      } finally {
        setCreatingFolder(false);
      }
    },
    [loadFolders]
  );

  if (loading) {
    return (
      <View style={styles.center}>
        <Text>Lade Dokumente...</Text>
      </View>
    );
  }

  return (
    <View style={styles.container}>
      <TextInput
        style={styles.searchInput}
        placeholder="Dokumente durchsuchen..."
        value={query}
        onChangeText={setQuery}
        autoCapitalize="none"
        autoCorrect={false}
        clearButtonMode="while-editing"
      />
      <FolderChips
        folders={folders}
        selectedFolderId={selectedFolderId}
        onSelect={onSelectFolder}
      />
      {error && (
        <View style={styles.errorBanner}>
          <Text style={styles.errorText}>{error}</Text>
        </View>
      )}
      <FlatList
        data={documents}
        keyExtractor={(item) => item.id}
        refreshControl={
          <RefreshControl refreshing={refreshing} onRefresh={onRefresh} />
        }
        ListEmptyComponent={
          <View style={styles.center}>
            <Text>
              {query.trim().length > 0
                ? "Keine Treffer für deine Suche."
                : "Keine Dokumente vorhanden."}
            </Text>
          </View>
        }
        renderItem={({ item }) => (
          <DocumentListItem
            document={item}
            onPress={(doc) =>
              navigation.navigate("DocumentDetail", { documentId: doc.id })
            }
          />
        )}
      />
      <FloatingActionButton
        onPress={onPickFile}
        disabled={uploading}
        loading={uploading}
      />
      <FolderPickerModal
        visible={pendingAsset !== null}
        folders={folders}
        creatingFolder={creatingFolder}
        onSelect={onUploadToFolder}
        onCreateFolder={onCreateFolder}
        onCancel={() => setPendingAsset(null)}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
  },
  center: {
    flex: 1,
    alignItems: "center",
    justifyContent: "center",
    padding: 24,
  },
  errorBanner: {
    backgroundColor: "#ffebee",
    padding: 10,
  },
  errorText: {
    color: "#c62828",
  },
  searchInput: {
    margin: 12,
    paddingHorizontal: 14,
    paddingVertical: 10,
    borderRadius: 8,
    borderWidth: 1,
    borderColor: "#ccc",
    backgroundColor: "#fff",
  },
});
