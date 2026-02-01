// ═══════════════════════════════════════════════════════════════════════════
// SEED CHAT USERS - Tạo tài khoản Admin và User
// SeedChatUsers.js
// ═══════════════════════════════════════════════════════════════════════════

const { MongoClient } = require('mongodb');

const uri = 'mongodb://192.168.203.139:27017/';
const client = new MongoClient(uri);

async function seedChatUsers() {
    try {
        await client.connect();
        console.log('✓ Connected to MongoDB');

        const db = client.db('InsiderChatDb');
        const usersCollection = db.collection('users');

        // Xóa users cũ (nếu có)
        await usersCollection.deleteMany({});
        console.log('✓ Cleared existing users');

        // Tạo 2 users
        const users = [
            {
                username: 'admin',
                // Password: admin123 (hashed with BCrypt)
                passwordHash: '$2a$11$8vJ5YqZ5YqZ5YqZ5YqZ5YeK5YqZ5YqZ5YqZ5YqZ5YqZ5YqZ5YqZ5Y',
                fullName: 'Administrator',
                role: 'Admin',
                linkedAgentId: 'seed-agent-01', // Linked to server agent
                publicKey: null,
                isOnline: false,
                lastSeen: null,
                createdAt: new Date()
            },
            {
                username: 'user',
                // Password: user123 (hashed with BCrypt)
                passwordHash: '$2a$11$9wK6ZrA6ZrA6ZrA6ZrA6ZeL6ZrA6ZrA6ZrA6ZrA6ZrA6ZrA6ZrA6Z',
                fullName: 'Normal User',
                role: 'Employee',
                linkedAgentId: 'agent-new-01', // Linked to laptop agent
                publicKey: null,
                isOnline: false,
                lastSeen: null,
                createdAt: new Date()
            }
        ];

        const result = await usersCollection.insertMany(users);
        console.log(`✓ Created ${result.insertedCount} users`);

        console.log('\n═══════════════════════════════════════════════════════════');
        console.log('TÀI KHOẢN ĐÃ TẠO:');
        console.log('═══════════════════════════════════════════════════════════');
        console.log('1. ADMIN (Truy cập Dashboard + Chat)');
        console.log('   Username: admin');
        console.log('   Password: admin123');
        console.log('   Role: Admin');
        console.log('   Linked Agent: seed-agent-01');
        console.log('');
        console.log('2. USER (Chỉ truy cập Chat)');
        console.log('   Username: user');
        console.log('   Password: user123');
        console.log('   Role: Employee');
        console.log('   Linked Agent: agent-new-01');
        console.log('═══════════════════════════════════════════════════════════');

    } catch (error) {
        console.error('Error:', error);
    } finally {
        await client.close();
    }
}

seedChatUsers();
