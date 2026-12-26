export function isRecipientEndpoint(url?: string): boolean {
  const path = url?.split(/[?#]/, 1)[0];

  if (!path) {
    return false;
  }

  return (
    /^\/workspace-invitations\/[^/]+\/(?:preview|respond)$/.test(path) ||
    /^\/workspace-ownership-transfers\/[^/]+\/(?:accept|decline)$/.test(path)
  );
}
