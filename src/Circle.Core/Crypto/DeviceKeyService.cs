using System.Security.Cryptography;
using NSec.Cryptography;

namespace Circle.Core.Crypto;

public static class DeviceKeyService
{
    public static (string PublicKeyBase64, string PrivateKeyBase64) GenerateKeyPair()
    {
        using var key = Key.Create(SignatureAlgorithm.Ed25519, new KeyCreationParameters { ExportPolicy = KeyExportPolicies.AllowPlaintextExport });
        var pub = Convert.ToBase64String(key.PublicKey.Export(KeyBlobFormat.RawPublicKey));
        var priv = Convert.ToBase64String(key.Export(KeyBlobFormat.RawPrivateKey));
        return (pub, priv);
    }

    public static byte[] Sign(string privateKeyBase64, byte[] data)
    {
        var privBytes = Convert.FromBase64String(privateKeyBase64);
        using var key = Key.Import(SignatureAlgorithm.Ed25519, privBytes, KeyBlobFormat.RawPrivateKey);
        return SignatureAlgorithm.Ed25519.Sign(key, data);
    }

    public static bool Verify(string publicKeyBase64, byte[] data, byte[] signature)
    {
        var pubBytes = Convert.FromBase64String(publicKeyBase64);
        var key = PublicKey.Import(SignatureAlgorithm.Ed25519, pubBytes, KeyBlobFormat.RawPublicKey);
        return SignatureAlgorithm.Ed25519.Verify(key, data, signature);
    }

    public static byte[] EncryptGroupPayload(byte[] groupKey, byte[] plaintext)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var cipher = new byte[plaintext.Length];
        var tag = new byte[16];
        using var aes = new AesGcm(groupKey, 16);
        aes.Encrypt(nonce, plaintext, cipher, tag);
        var result = new byte[nonce.Length + cipher.Length + tag.Length];
        nonce.CopyTo(result, 0);
        cipher.CopyTo(result, nonce.Length);
        tag.CopyTo(result, nonce.Length + cipher.Length);
        return result;
    }

    public static byte[] DecryptGroupPayload(byte[] groupKey, byte[] payload)
    {
        var nonce = payload.AsSpan(0, 12);
        var cipherLen = payload.Length - 12 - 16;
        var cipher = payload.AsSpan(12, cipherLen);
        var tag = payload.AsSpan(12 + cipherLen, 16);
        var plain = new byte[cipherLen];
        using var aes = new AesGcm(groupKey, 16);
        aes.Decrypt(nonce, cipher, tag, plain);
        return plain;
    }

    public static byte[] GenerateGroupKey() => RandomNumberGenerator.GetBytes(32);
}
