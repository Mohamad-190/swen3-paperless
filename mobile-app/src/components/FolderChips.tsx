import React from "react";
import { ScrollView, StyleSheet, Text, TouchableOpacity } from "react-native";
import { FolderDto } from "../types/dtos";

interface Props {
  folders: FolderDto[];
  selectedFolderId: string | null;
  onSelect: (folderId: string | null) => void;
}

export default function FolderChips({
  folders,
  selectedFolderId,
  onSelect,
}: Props) {
  return (
    <ScrollView
      horizontal
      showsHorizontalScrollIndicator={false}
      style={styles.row}
      contentContainerStyle={styles.content}
    >
      <Chip
        label="Alle Dokumente"
        selected={selectedFolderId === null}
        onPress={() => onSelect(null)}
      />
      {folders.map((folder) => (
        <Chip
          key={folder.id}
          label={`${folder.name} (${folder.documentCount})`}
          selected={selectedFolderId === folder.id}
          onPress={() => onSelect(folder.id)}
        />
      ))}
    </ScrollView>
  );
}

function Chip({
  label,
  selected,
  onPress,
}: {
  label: string;
  selected: boolean;
  onPress: () => void;
}) {
  return (
    <TouchableOpacity
      style={[styles.chip, selected && styles.chipSelected]}
      onPress={onPress}
    >
      <Text style={[styles.chipText, selected && styles.chipTextSelected]}>
        {label}
      </Text>
    </TouchableOpacity>
  );
}

const styles = StyleSheet.create({
  row: {
    flexGrow: 0,
  },
  content: {
    paddingHorizontal: 12,
    paddingBottom: 8,
    gap: 8,
  },
  chip: {
    paddingHorizontal: 14,
    paddingVertical: 8,
    borderRadius: 16,
    backgroundColor: "#eceff1",
    marginRight: 8,
  },
  chipSelected: {
    backgroundColor: "#1565c0",
  },
  chipText: {
    color: "#444",
    fontSize: 13,
    fontWeight: "600",
  },
  chipTextSelected: {
    color: "#fff",
  },
});
