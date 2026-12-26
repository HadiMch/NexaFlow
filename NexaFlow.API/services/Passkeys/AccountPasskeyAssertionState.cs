namespace NexaFlow.API.Services.Passkeys;

public static class AccountPasskeyAssertionState
{
    public static bool TryValidate(
        byte[]? authenticatorData,
        bool storedBackupEligible,
        uint storedSignatureCounter,
        uint receivedSignatureCounter,
        out bool backupState)
    {
        backupState = false;

        if (authenticatorData is null ||
            authenticatorData.Length < 37)
            return false;

        var flags = authenticatorData[32];

        var backupEligible = (flags & 0x08) != 0;
        var receivedBackupState = (flags & 0x10) != 0;

        if (backupEligible != storedBackupEligible)
            return false;

        if (receivedBackupState && !backupEligible)
            return false;

        if (storedSignatureCounter != 0 &&
            receivedSignatureCounter != 0 &&
            receivedSignatureCounter <= storedSignatureCounter)
            return false;

        backupState = receivedBackupState;
        return true;
    }
}