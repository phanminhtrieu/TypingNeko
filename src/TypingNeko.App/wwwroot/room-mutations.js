export async function syncRoom(groupId) {
    const response = await fetch(`/api/hypothesis/rooms/${encodeURIComponent(groupId)}/sync`, {
        method: "POST",
        headers: { "Accept": "application/json" },
        credentials: "same-origin"
    });
    if (!response.ok) throw new Error(await response.text());
    return await response.json();
}

export async function updateVocabulary(id, groupId, isActive, isPhraseConfirmed) {
    const params = new URLSearchParams({ groupId });
    if (isActive !== null) params.set("isActive", String(isActive));
    if (isPhraseConfirmed !== null) params.set("isPhraseConfirmed", String(isPhraseConfirmed));
    const response = await fetch(`/api/vocabulary/${encodeURIComponent(id)}?${params}`, {
        method: "PATCH",
        headers: { "Accept": "application/json" },
        credentials: "same-origin"
    });
    if (!response.ok) throw new Error(await response.text());
    return await response.json();
}
