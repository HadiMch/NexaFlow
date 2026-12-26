export function getAiStreamingErrorMessage(
  code: string,
): string {
  switch (code) {
    case "output_limit":
      return "The response reached its length limit. Try asking a more focused question.";

    case "access_revoked":
      return "Access to this conversation is no longer available.";

    case "timeout":
      return "The response took too long. Please try again.";

    case "daily_quota_exceeded":
      return "Your daily AI limit has been reached. You can continue after midnight UTC.";

    case "rate_limited":
      return "The AI service is temporarily busy. Please try again shortly.";

    default:
      return "The response could not be completed. You can retry your message.";
  }
}
