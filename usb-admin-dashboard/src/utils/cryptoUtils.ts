
// Utility to convert ArrayBuffer to Base64
export const arrayBufferToBase64 = (buffer: ArrayBuffer): string => {
    let binary = '';
    const bytes = new Uint8Array(buffer);
    const len = bytes.byteLength;
    for (let i = 0; i < len; i++) {
        binary += String.fromCharCode(bytes[i]);
    }
    return window.btoa(binary);
};

// Utility to convert Base64 to ArrayBuffer
export const base64ToArrayBuffer = (base64: string): ArrayBuffer => {
    const binary_string = window.atob(base64);
    const len = binary_string.length;
    const bytes = new Uint8Array(len);
    for (let i = 0; i < len; i++) {
        bytes[i] = binary_string.charCodeAt(i);
    }
    return bytes.buffer;
};

// Generate RSA-OAEP Key Pair (2048 bits)
export const generateKeyPair = async (): Promise<CryptoKeyPair> => {
    return await window.crypto.subtle.generateKey(
        {
            name: "RSA-OAEP",
            modulusLength: 2048,
            publicExponent: new Uint8Array([1, 0, 1]),
            hash: "SHA-256",
        },
        true,
        ["encrypt", "decrypt"]
    );
};

// Export Public Key (SPKI) -> Send to Server
export const exportPublicKey = async (key: CryptoKey): Promise<string> => {
    const exported = await window.crypto.subtle.exportKey("spki", key);
    return arrayBufferToBase64(exported);
};

// Export Private Key (PKCS8) -> Save to LocalStorage (carefully)
export const exportPrivateKey = async (key: CryptoKey): Promise<string> => {
    const exported = await window.crypto.subtle.exportKey("pkcs8", key);
    return arrayBufferToBase64(exported);
};

// Import Public Key (from Server)
export const importPublicKey = async (base64Key: string): Promise<CryptoKey> => {
    const binaryDer = base64ToArrayBuffer(base64Key);
    return await window.crypto.subtle.importKey(
        "spki",
        binaryDer,
        {
            name: "RSA-OAEP",
            hash: "SHA-256",
        },
        true,
        ["encrypt"]
    );
};

// Import Private Key (from LocalStorage)
export const importPrivateKey = async (base64Key: string): Promise<CryptoKey> => {
    const binaryDer = base64ToArrayBuffer(base64Key);
    return await window.crypto.subtle.importKey(
        "pkcs8",
        binaryDer,
        {
            name: "RSA-OAEP",
            hash: "SHA-256",
        },
        true,
        ["decrypt"]
    );
};

// Encrypt Message:
// 1. Generate random AES key
// 2. Encrypt content with AES-GCM
// 3. Encrypt AES key with each recipient's Public RSA Key
export const encryptMessage = async (
    content: string,
    recipientPublicKeys: { [userId: string]: CryptoKey }
): Promise<string> => {
    // 1. Generate AES-GCM Key
    const messageKey = await window.crypto.subtle.generateKey(
        { name: "AES-GCM", length: 256 },
        true,
        ["encrypt", "decrypt"]
    );

    // 2. Encrypt Content
    const iv = window.crypto.getRandomValues(new Uint8Array(12));
    const encoder = new TextEncoder();
    const encodedContent = encoder.encode(content);

    const encryptedContentBuffer = await window.crypto.subtle.encrypt(
        { name: "AES-GCM", iv: iv },
        messageKey,
        encodedContent
    );

    // 3. Encrypt AES Key for each recipient
    // Export AES key raw first to wrap it? Or use wrapKey?
    // Using export/encrypt manually is often simpler for multi-recipient.
    const rawMessageKey = await window.crypto.subtle.exportKey("raw", messageKey);

    const encryptedKeys: { [userId: string]: string } = {};

    for (const [userId, pubKey] of Object.entries(recipientPublicKeys)) {
        if (!pubKey) continue;
        const encryptedKeyBuffer = await window.crypto.subtle.encrypt(
            { name: "RSA-OAEP" },
            pubKey,
            rawMessageKey
        );
        encryptedKeys[userId] = arrayBufferToBase64(encryptedKeyBuffer);
    }

    // Construct Payload
    const payload = {
        iv: arrayBufferToBase64(iv.buffer),
        ct: arrayBufferToBase64(encryptedContentBuffer), // CipherText
        keys: encryptedKeys
    };

    return JSON.stringify(payload);
};

// Decrypt Message
export const decryptMessage = async (
    encryptedPayloadJson: string,
    myPrivateKey: CryptoKey,
    myUserId: string
): Promise<string> => {
    try {
        const payload = JSON.parse(encryptedPayloadJson);

        // Check if this is actually an encrypted message structure
        if (!payload.iv || !payload.ct || !payload.keys) {
            // Not encrypted or legacy message
            return encryptedPayloadJson;
        }

        const myEncryptedKey = payload.keys[myUserId];
        if (!myEncryptedKey) {
            throw new Error("No encryption key found for this user");
        }

        // 1. Decrypt AES Key
        const rawMessageKey = await window.crypto.subtle.decrypt(
            { name: "RSA-OAEP" },
            myPrivateKey,
            base64ToArrayBuffer(myEncryptedKey)
        );

        const messageKey = await window.crypto.subtle.importKey(
            "raw",
            rawMessageKey,
            "AES-GCM",
            false,
            ["decrypt"]
        );

        // 2. Decrypt Content
        const decryptedContentBuffer = await window.crypto.subtle.decrypt(
            { name: "AES-GCM", iv: base64ToArrayBuffer(payload.iv) },
            messageKey,
            base64ToArrayBuffer(payload.ct)
        );

        const decoder = new TextDecoder();
        return decoder.decode(decryptedContentBuffer);

    } catch (e) {
        // If it was a JSON parse error, it might be a legacy plaintext message
        if (e instanceof SyntaxError) {
            return encryptedPayloadJson;
        }

        // If it was a decryption error (but valid JSON structure), return a user-friendly message
        console.error("Decryption failed details:", e);
        try {
            const payload = JSON.parse(encryptedPayloadJson);
            console.log('Decryption Debug Info:', {
                myUserId,
                payloadKeys: payload.keys ? Object.keys(payload.keys) : 'No keys field',
                hasMyKey: payload.keys && payload.keys[myUserId] ? 'Yes' : 'No'
            });
        } catch { }

        return "🔒 Tin nhắn được bảo mật (Không thể giải mã)";
    }
};
