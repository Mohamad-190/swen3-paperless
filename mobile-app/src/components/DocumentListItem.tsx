import React from "react";
import { StyleSheet, Text, TouchableOpacity, View } from "react-native";
import { DocumentDto } from "../types/dtos";
import { statusColor, formatDate } from "../logic/documentDisplay";

interface Props {
  document: DocumentDto;
  onPress: (document: DocumentDto) => void;
}

export default function DocumentListItem({ document, onPress }: Props) {
  return (
    <TouchableOpacity style={styles.row} onPress={() => onPress(document)}>
      <View style={styles.info}>
        <Text style={styles.title} numberOfLines={1}>
          {document.title}
        </Text>
        <Text style={styles.fileName} numberOfLines={1}>
          {document.fileName}
        </Text>
        <Text style={styles.date}>{formatDate(document.uploadedAt)}</Text>
      </View>
      <View
        style={[styles.badge, { backgroundColor: statusColor(document.status) }]}
      >
        <Text style={styles.badgeText}>{document.status}</Text>
      </View>
    </TouchableOpacity>
  );
}

const styles = StyleSheet.create({
  row: {
    flexDirection: "row",
    alignItems: "center",
    justifyContent: "space-between",
    paddingVertical: 12,
    paddingHorizontal: 16,
    borderBottomWidth: 1,
    borderBottomColor: "#e0e0e0",
  },
  info: {
    flex: 1,
    marginRight: 8,
  },
  title: {
    fontSize: 16,
    fontWeight: "600",
  },
  fileName: {
    fontSize: 13,
    color: "#555",
    marginTop: 2,
  },
  date: {
    fontSize: 12,
    color: "#888",
    marginTop: 4,
  },
  badge: {
    paddingHorizontal: 10,
    paddingVertical: 4,
    borderRadius: 12,
  },
  badgeText: {
    color: "#fff",
    fontSize: 12,
    fontWeight: "600",
  },
});
