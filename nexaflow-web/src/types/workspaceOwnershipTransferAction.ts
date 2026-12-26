export type OwnershipTransferAction =
  | {
      type: "issue";
      recipientUserId: string;
      password: string;
    }
  | {
      type: "accept";
      transferId: string;
      password: string;
    }
  | {
      type: "decline";
      transferId: string;
    }
  | {
      type: "cancel";
      transferId: string;
    };
