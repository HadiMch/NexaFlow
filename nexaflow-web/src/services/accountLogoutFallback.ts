import {
  getPreviousAccountSelections,
} from "./accountSelectionHistory";

import {
  rememberedSessionService,
} from "./rememberedSessionService";

export async function getLogoutFallbackSessions(
  signedOutSessionId: string,
): Promise<string[]> {
  const previous = getPreviousAccountSelections(
    signedOutSessionId,
  );

  if (previous.length === 0) return [];

  const remembered = await rememberedSessionService.list();

  const available = new Set(
    remembered.map((account) => account.sessionId),
  );

  return previous.filter((id) => available.has(id));
}
