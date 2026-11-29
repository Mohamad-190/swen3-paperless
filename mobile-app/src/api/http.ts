export async function handleResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    throw new Error(`Server antwortete mit Status ${response.status}`);
  }
  if (response.status === 204) {
    return undefined as T;
  }
  return response.json() as Promise<T>;
}
