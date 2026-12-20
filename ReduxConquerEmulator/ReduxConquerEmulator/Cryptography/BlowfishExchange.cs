using System.Numerics;
using System.Security.Cryptography;

namespace Redux.Cryptography
{
    public class ServerKeyExchange
    {
        private const string P = "E7A69EBDF105F2A6BBDEAD7E798F76A209AD73FB466431E2E7352ED262F8C558F10BEFEA977DE9E21DCEE9B04D245F300ECCBBA03E72630556D011023F9E857F";
        private const string G = "05";
        private const int PAD_LENGTH = 11;
        private const int JUNK_LENGTH = 12;
        private const string TQSERVER = "TQServer";

        private KeyExchange _keyExchange;
        private byte[] _clientIV;
        private byte[] _serverIV;

        public byte[] CreateServerKeyPacket()
        {
            _clientIV = new byte[8];
            _serverIV = new byte[8];

            _keyExchange = new KeyExchange(P, G);

            return GeneratePacket();
        }

        public void HandleClientKeyPacket(string publicKey, ref GameCryptography crypto)
        {
            var key = _keyExchange.ComputeKey(publicKey);
            crypto.SetKey(key);
            crypto.SetIvs(_clientIV, _serverIV);
        }

        public unsafe byte[] GeneratePacket()
        {
            var pad = new byte[PAD_LENGTH];
            var junk = new byte[JUNK_LENGTH];

            Common.Random.NextBytes(pad);
            Common.Random.NextBytes(junk);

            var publicKey = _keyExchange.PublicKeyHex;

            var size = 28 + PAD_LENGTH + JUNK_LENGTH + _clientIV.Length + _serverIV.Length + P.Length + G.Length + publicKey.Length + 8;

            var buffer = new byte[size];
            fixed (byte* ptr = buffer, pPad = pad, pJunk = junk, pClientIV = _clientIV, pServerIV = _serverIV)
            {
                var offset = 0;

                MSVCRT.memcpy(ptr + offset, pPad, PAD_LENGTH);
                offset += PAD_LENGTH;

                *((int*)(ptr + offset)) = size - PAD_LENGTH;
                offset += 4;

                *((int*)(ptr + offset)) = JUNK_LENGTH;
                offset += 4;

                MSVCRT.memcpy(ptr + offset, pJunk, JUNK_LENGTH);
                offset += JUNK_LENGTH;

                *((int*)(ptr + offset)) = _clientIV.Length;
                offset += 4;

                MSVCRT.memcpy(ptr + offset, pClientIV, _clientIV.Length);
                offset += _clientIV.Length;

                *((int*)(ptr + offset)) = _serverIV.Length;
                offset += 4;

                MSVCRT.memcpy(ptr + offset, pServerIV, _serverIV.Length);
                offset += _serverIV.Length;

                *((int*)(ptr + offset)) = P.Length;
                offset += 4;

                P.CopyTo(ptr + offset);
                offset += P.Length;

                *((int*)(ptr + offset)) = G.Length;
                offset += 4;

                G.CopyTo(ptr + offset);
                offset += G.Length;

                *((int*)(ptr + offset)) = publicKey.Length;
                offset += 4;

                publicKey.CopyTo(ptr + offset);
                offset += publicKey.Length;

                TQSERVER.CopyTo(ptr + offset);
            }

            return buffer;
        }
    }

    /// <summary>
    /// Diffie-Hellman em C# puro, imitando o DH do OpenSSL 1.0 que o servidor
    /// usava antes: a chave pública vai em hexadecimal maiúsculo sem bytes zero
    /// à esquerda (BN_bn2hex), e a chave compartilhada sai como em
    /// DH_compute_key, em big-endian sem zeros à esquerda, dentro de um buffer
    /// do tamanho de P (o resto fica zerado).
    /// </summary>
    public sealed class KeyExchange
    {
        private readonly BigInteger _p;
        private readonly BigInteger _privateKey;
        private readonly int _primeLength;

        public string PublicKeyHex { get; }

        public KeyExchange(string pHex, string gHex)
        {
            _p = FromHex(pHex);
            var g = FromHex(gHex);
            _primeLength = _p.GetByteCount(isUnsigned: true);

            // Igual ao OpenSSL 1.0: chave privada aleatória com (bits de P - 1) bits.
            int bits = (int)_p.GetBitLength() - 1;
            var raw = new byte[(bits + 7) / 8];
            RandomNumberGenerator.Fill(raw);
            int extra = raw.Length * 8 - bits;
            raw[0] &= (byte)(0xFF >> extra);
            raw[0] |= (byte)(0x80 >> extra);
            _privateKey = new BigInteger(raw, isUnsigned: true, isBigEndian: true);

            PublicKeyHex = ToHex(BigInteger.ModPow(g, _privateKey, _p));
        }

        public byte[] ComputeKey(string otherPublicKeyHex)
        {
            var shared = BigInteger.ModPow(FromHex(otherPublicKeyHex), _privateKey, _p);
            var bytes = shared.ToByteArray(isUnsigned: true, isBigEndian: true);
            var key = new byte[_primeLength];
            Buffer.BlockCopy(bytes, 0, key, 0, bytes.Length);
            return key;
        }

        /// <summary>
        /// Igual ao BN_hex2bn: lê os dígitos hexadecimais do começo da string
        /// e para no primeiro caractere que não for hexadecimal (o cliente pode
        /// mandar '\0' ou lixo depois da chave).
        /// </summary>
        public static BigInteger FromHex(string hex)
        {
            int n = 0;
            while (n < hex.Length && Uri.IsHexDigit(hex[n])) n++;
            if (n == 0) return BigInteger.Zero;
            var digits = hex.Substring(0, n);
            return new BigInteger(Convert.FromHexString(n % 2 == 0 ? digits : "0" + digits), isUnsigned: true, isBigEndian: true);
        }

        public static string ToHex(BigInteger value)
        {
            if (value.IsZero) return "0";
            return Convert.ToHexString(value.ToByteArray(isUnsigned: true, isBigEndian: true));
        }
    }
}
