import React, { useState } from "react";
import {
  ActivityIndicator,
  Modal,
  StyleSheet,
  Text,
  TextInput,
  TouchableOpacity,
  View,
} from "react-native";
import { FolderDto } from "../types/dtos";

interface Props {
  visible: boolean;
  folders: FolderDto[];
  creatingFolder: boolean;
  onSelect: (folderId: string | null) => void;
  onCreateFolder: (name: string) => Promise<void>;
  onCancel: () => void;
}

export default function FolderPickerModal({
  visible,
  folders,
  creatingFolder,
  onSelect,
  onCreateFolder,
  onCancel,
}: Props) {
  const [newFolderName, setNewFolderName] = useState("");

  const handleCreate = async () => {
    const name = newFolderName.trim();
    if (name.length === 0) {
      return;
    }
    await onCreateFolder(name);
    setNewFolderName("");
  };

  return (
    <Modal visible={visible} animationType="slide" transparent onRequestClose={onCancel}>
      <View style={styles.overlay}>
        <View style={styles.sheet}>
          <Text style={styles.heading}>Ordner wählen</Text>

          <TouchableOpacity style={styles.row} onPress={() => onSelect(null)}>
            <Text style={styles.rowText}>Kein Ordner</Text>
          </TouchableOpacity>

          {folders.map((folder) => (
            <TouchableOpacity
              key={folder.id}
              style={styles.row}
              onPress={() => onSelect(folder.id)}
            >
              <Text style={styles.rowText}>{folder.name}</Text>
            </TouchableOpacity>
          ))}

          <View style={styles.newFolderRow}>
            <TextInput
              style={styles.input}
              placeholder="Neuer Ordner..."
              value={newFolderName}
              onChangeText={setNewFolderName}
            />
            <TouchableOpacity
              style={styles.createButton}
              onPress={handleCreate}
              disabled={creatingFolder || newFolderName.trim().length === 0}
            >
              {creatingFolder ? (
                <ActivityIndicator color="#fff" />
              ) : (
                <Text style={styles.createButtonText}>Anlegen</Text>
              )}
            </TouchableOpacity>
          </View>

          <TouchableOpacity style={styles.cancelButton} onPress={onCancel}>
            <Text style={styles.cancelButtonText}>Abbrechen</Text>
          </TouchableOpacity>
        </View>
      </View>
    </Modal>
  );
}

const styles = StyleSheet.create({
  overlay: {
    flex: 1,
    backgroundColor: "rgba(0,0,0,0.4)",
    justifyContent: "flex-end",
  },
  sheet: {
    backgroundColor: "#fff",
    borderTopLeftRadius: 16,
    borderTopRightRadius: 16,
    padding: 20,
  },
  heading: {
    fontSize: 16,
    fontWeight: "700",
    marginBottom: 12,
  },
  row: {
    paddingVertical: 12,
    borderBottomWidth: 1,
    borderBottomColor: "#eee",
  },
  rowText: {
    fontSize: 15,
  },
  newFolderRow: {
    flexDirection: "row",
    alignItems: "center",
    marginTop: 16,
    gap: 8,
  },
  input: {
    flex: 1,
    borderWidth: 1,
    borderColor: "#ccc",
    borderRadius: 8,
    paddingHorizontal: 12,
    paddingVertical: 8,
  },
  createButton: {
    backgroundColor: "#1565c0",
    paddingHorizontal: 16,
    paddingVertical: 10,
    borderRadius: 8,
  },
  createButtonText: {
    color: "#fff",
    fontWeight: "600",
  },
  cancelButton: {
    marginTop: 16,
    alignItems: "center",
    paddingVertical: 10,
  },
  cancelButtonText: {
    color: "#c62828",
    fontWeight: "600",
  },
});
