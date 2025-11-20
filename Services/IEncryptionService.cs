public interface IEncryptionService
{
    string Encrypt(string plainText);
    string Decrypt(string cipherText);

    string SafeDecrypt(string value);
}
