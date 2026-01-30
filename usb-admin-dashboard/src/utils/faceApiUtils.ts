// import * as faceapi from 'face-api.js';
const faceapi = (window as any).faceapi;

// URL to load models from (using GitHub Pages of the author)
const MODEL_URL = '/models';

export const loadFaceApiModels = async () => {
    try {
        console.log('Loading FaceAPI models...');

        // Attempt to initialize backend, fallback to CPU if WebGL fails
        try {
            await faceapi.tf.setBackend('webgl');
            await faceapi.tf.ready();
        } catch (e) {
            console.warn('WebGL initialization failed, falling back to CPU', e);
            try {
                await faceapi.tf.setBackend('cpu');
                await faceapi.tf.ready();
            } catch (cpuError) {
                console.error('CPU backend initialization failed', cpuError);
                throw cpuError;
            }
        }

        // Load Tiny Face Detector (much lighter than SSD Mobilenet V1)
        await faceapi.nets.tinyFaceDetector.loadFromUri(MODEL_URL);

        // Keep Landmark and Recognition for features/descriptor
        await faceapi.nets.faceLandmark68Net.loadFromUri(MODEL_URL);
        await faceapi.nets.faceRecognitionNet.loadFromUri(MODEL_URL);

        // Optional: Load Expression Net only if needed
        // await faceapi.nets.faceExpressionNet.loadFromUri(MODEL_URL);

        console.log('FaceAPI models loaded successfully');
        return true;
    } catch (error: any) {
        console.error('Error loading FaceAPI models:', error);
        // Log fetch errors specifically
        if (error instanceof Error) {
            console.error('Error message:', error.message);
            console.error('Error stack:', error.stack);
        }
        return false;
    }
};

export const detectFace = async (videoElement: HTMLVideoElement) => {
    // Detect single face using TinyFaceDetector for speed
    // inputSize: 224, 320, 416, 512, 608 (smaller = faster but less accurate)
    // scoreThreshold: minimum confidence
    const options = new faceapi.TinyFaceDetectorOptions({ inputSize: 224, scoreThreshold: 0.5 });

    const detection = await faceapi.detectSingleFace(videoElement, options)
        .withFaceLandmarks()
        .withFaceDescriptor();

    return detection;
};

export const descriptorToString = (descriptor: Float32Array) => {
    return JSON.stringify(Array.from(descriptor));
};

// ==========================================
// LIVENESS DETECTION UTILS
// ==========================================

const getEuclideanDistance = (p1: any, p2: any) => {
    return Math.sqrt(Math.pow(p1.x - p2.x, 2) + Math.pow(p1.y - p2.y, 2));
};

// Calculate Eye Aspect Ratio (EAR) to detect blinking
export const isBlinking = (landmarks: any) => {
    const leftEye = landmarks.getLeftEye();
    const rightEye = landmarks.getRightEye();

    const getEAR = (eye: any[]) => {
        const A = getEuclideanDistance(eye[1], eye[5]);
        const B = getEuclideanDistance(eye[2], eye[4]);
        const C = getEuclideanDistance(eye[0], eye[3]);
        return (A + B) / (2.0 * C);
    };

    const leftEAR = getEAR(leftEye);
    const rightEAR = getEAR(rightEye);
    const avgEAR = (leftEAR + rightEAR) / 2.0;

    // Threshold for blinking (typically 0.2 - 0.3)
    return avgEAR < 0.25;
};

// Detect Head Rotation (Yaw)
// Returns: 'Center', 'Left', 'Right'
export const getHeadPose = (landmarks: any) => {
    const nose = landmarks.getNose()[3]; // Tip of nose
    const leftJaw = landmarks.getJawOutline()[0];
    const rightJaw = landmarks.getJawOutline()[16];

    const distToLeft = Math.abs(nose.x - leftJaw.x);
    const distToRight = Math.abs(nose.x - rightJaw.x);
    const ratio = distToLeft / (distToLeft + distToRight);

    if (ratio < 0.35) return 'Turn Right'; // Nose closer to left side of image (mirror effect needs checking, but usually image is mirrored)
    if (ratio > 0.65) return 'Turn Left';
    return 'Center';
};

// Detect Smile (Mouth Aspect Ratio)
export const isSmiling = (landmarks: any) => {
    const mouth = landmarks.getMouth();
    // Width: 0 (left corner) to 6 (right corner)
    // Height: 14 (top lip bottom) to 18 (bottom lip top) - inner lip
    // Or outer lip: 3 (top) to 9 (bottom)

    // Simple width check doesn't work well due to distance. 
    // Ratio of Mouth Width / Jaw Width is better.
    const jawWidth = getEuclideanDistance(landmarks.getJawOutline()[0], landmarks.getJawOutline()[16]);
    const mouthWidth = getEuclideanDistance(mouth[0], mouth[6]);

    return (mouthWidth / jawWidth) > 0.1; // Lowered threshold for easier detection
};

// Detect Head Pitch (Up/Down) - Rough Estimate
export const getHeadPitch = (landmarks: any) => {
    const noseTop = landmarks.getNose()[0];
    const noseBottom = landmarks.getNose()[3];
    const chin = landmarks.getJawOutline()[8];

    const noseLength = noseBottom.y - noseTop.y;
    const chinLength = chin.y - noseBottom.y;

    const ratio = noseLength / chinLength;

    // When looking down (chin to chest), chinLength shortens visually significantly vs noseLength
    if (ratio > 0.8) return 'Down'; // Threshold adjusted from testing observation guess

    return 'Center';
};

// ==========================================
// MOTION DETECTION (Simple Frame Diff)
// ==========================================
export const createMotionDetector = () => {
    const canvas = document.createElement('canvas');
    canvas.width = 64; // Low res for performance
    canvas.height = 48;
    const ctx = canvas.getContext('2d', { willReadFrequently: true });
    let prevData: Uint8ClampedArray | null = null;

    return {
        checkMotion: (video: HTMLVideoElement) => {
            if (!ctx) return 0;

            // Draw current frame (scaled down)
            ctx.drawImage(video, 0, 0, canvas.width, canvas.height);
            const data = ctx.getImageData(0, 0, canvas.width, canvas.height).data;

            if (!prevData) {
                prevData = data;
                return 0;
            }

            let score = 0;
            // Simple pixel diff
            for (let i = 0; i < data.length; i += 4) {
                const rDiff = Math.abs(data[i] - prevData[i]);
                const gDiff = Math.abs(data[i + 1] - prevData[i + 1]);
                const bDiff = Math.abs(data[i + 2] - prevData[i + 2]);
                score += (rDiff + gDiff + bDiff);
            }

            prevData = data;

            // Normalize: Max possible diff is 255 * 3 * numPixels
            const maxScore = 255 * 3 * (canvas.width * canvas.height);
            return score / maxScore;
        }
    };
};
