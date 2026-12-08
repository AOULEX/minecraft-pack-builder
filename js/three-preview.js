/**
 * موتور نمایشگر ۳ بعدی بلاک ماینکرفت با Three.js و فال‌بک ایزومتریک ۲ بعدی
 * 3D Minecraft Block Previewer Engine
 */

class Block3DViewer {
    constructor(containerId) {
        this.container = document.getElementById(containerId);
        this.is3D = false;
        this.autoRotate = true;

        // نقشه‌های بافت ۶ وجه مکعب ماینکرفت
        // ترتیب Three.js BoxGeometry:
        // 0: +X (Right)
        // 1: -X (Left)
        // 2: +Y (Top)
        // 3: -Y (Bottom)
        // 4: +Z (Front)
        // 5: -Z (Back)
        this.faceTextures = {
            top: null,
            bottom: null,
            side: null,
            front: null
        };

        this.init();
    }

    init() {
        if (!this.container) return;

        // بررسی در دسترس بودن Three.js
        if (typeof THREE !== 'undefined') {
            this.initThreeJS();
        } else {
            console.warn('Three.js در دسترس نیست، حالت ایزومتریک 2D فعال می‌شود.');
            this.init2DFallback();
        }

        this.setupControls();
    }

    initThreeJS() {
        this.is3D = true;
        const width = this.container.clientWidth || 300;
        const height = this.container.clientHeight || 300;

        // صحنه
        this.scene = new THREE.Scene();

        // دوربین پرسپکتیو
        this.camera = new THREE.PerspectiveCamera(45, width / height, 0.1, 1000);
        this.camera.position.set(2.2, 1.8, 2.5);
        this.camera.lookAt(0, 0, 0);

        // رندرر
        this.renderer = new THREE.WebGLRenderer({ alpha: true, antialias: false });
        this.renderer.setSize(width, height);
        this.renderer.setPixelRatio(window.devicePixelRatio || 1);
        this.renderer.shadowMap.enabled = false;
        this.container.appendChild(this.renderer.domElement);

        // نورپردازی سبک ماینکرفت
        const ambientLight = new THREE.AmbientLight(0xffffff, 0.75);
        this.scene.add(ambientLight);

        const dirLight = new THREE.DirectionalLight(0xffffff, 0.6);
        dirLight.position.set(5, 10, 7.5);
        this.scene.add(dirLight);

        // هندسه مکعب
        const geometry = new THREE.BoxGeometry(1, 1, 1);

        // مواد ۶ وجه
        this.materials = [];
        for (let i = 0; i < 6; i++) {
            this.materials.push(new THREE.MeshLambertMaterial({
                color: 0xffffff,
                transparent: true
            }));
        }

        this.cube = new THREE.Mesh(geometry, this.materials);
        this.scene.add(this.cube);

        // کنترل‌های چرخش با ماوس
        this.isDragging = false;
        this.prevMousePos = { x: 0, y: 0 };
        this.targetRotation = { x: 0.35, y: -0.65 };

        this.cube.rotation.x = this.targetRotation.x;
        this.cube.rotation.y = this.targetRotation.y;

        const canvasEl = this.renderer.domElement;

        canvasEl.addEventListener('mousedown', (e) => {
            this.isDragging = true;
            this.autoRotate = false;
            this.prevMousePos = { x: e.clientX, y: e.clientY };
        });

        window.addEventListener('mousemove', (e) => {
            if (!this.isDragging) return;
            const deltaX = e.clientX - this.prevMousePos.x;
            const deltaY = e.clientY - this.prevMousePos.y;

            this.cube.rotation.y += deltaX * 0.01;
            this.cube.rotation.x += deltaY * 0.01;

            this.prevMousePos = { x: e.clientX, y: e.clientY };
        });

        window.addEventListener('mouseup', () => {
            this.isDragging = false;
        });

        // پشتیبانی از تاچ در موبایل/تبلت
        canvasEl.addEventListener('touchstart', (e) => {
            this.isDragging = true;
            this.autoRotate = false;
            this.prevMousePos = { x: e.touches[0].clientX, y: e.touches[0].clientY };
        }, { passive: true });

        window.addEventListener('touchmove', (e) => {
            if (!this.isDragging) return;
            const deltaX = e.touches[0].clientX - this.prevMousePos.x;
            const deltaY = e.touches[0].clientY - this.prevMousePos.y;

            this.cube.rotation.y += deltaX * 0.01;
            this.cube.rotation.x += deltaY * 0.01;

            this.prevMousePos = { x: e.touches[0].clientX, y: e.touches[0].clientY };
        }, { passive: true });

        window.addEventListener('touchend', () => {
            this.isDragging = false;
        });

        // زوم با اسکرول ماوس
        canvasEl.addEventListener('wheel', (e) => {
            e.preventDefault();
            const zoomSpeed = 0.001;
            const newZ = this.camera.position.z + e.deltaY * zoomSpeed;
            if (newZ > 1.4 && newZ < 5.0) {
                const ratio = newZ / this.camera.position.z;
                this.camera.position.x *= ratio;
                this.camera.position.y *= ratio;
                this.camera.position.z = newZ;
            }
        }, { passive: false });

        // تغییر سایز ریسپانسیو
        window.addEventListener('resize', () => {
            if (!this.container) return;
            const w = this.container.clientWidth;
            const h = this.container.clientHeight;
            this.camera.aspect = w / h;
            this.camera.updateProjectionMatrix();
            this.renderer.setSize(w, h);
        });

        // حلقه انیمیشن
        this.animate = () => {
            requestAnimationFrame(this.animate);
            if (this.autoRotate && !this.isDragging) {
                this.cube.rotation.y += 0.008;
            }
            this.renderer.render(this.scene, this.camera);
        };
        this.animate();
    }

    init2DFallback() {
        this.is3D = false;
        this.fallbackCanvas = document.createElement('canvas');
        this.fallbackCanvas.width = 300;
        this.fallbackCanvas.height = 300;
        this.fallbackCtx = this.fallbackCanvas.getContext('2d');
        this.container.appendChild(this.fallbackCanvas);
        this.render2DFallback();
    }

    render2DFallback() {
        if (!this.fallbackCtx) return;
        const ctx = this.fallbackCtx;
        const w = this.fallbackCanvas.width;
        const h = this.fallbackCanvas.height;
        ctx.clearRect(0, 0, w, h);

        const cx = w / 2;
        const cy = h / 2;
        const r = 70;

        // رسم مکعب ایزومتریک ۲ بعدی با سایه‌های کلاسیک ماینکرفت
        // وجه بالا (روشن)
        ctx.beginPath();
        ctx.moveTo(cx, cy - r);
        ctx.lineTo(cx + r * 0.86, cy - r * 0.5);
        ctx.lineTo(cx, cy);
        ctx.lineTo(cx - r * 0.86, cy - r * 0.5);
        ctx.closePath();
        ctx.fillStyle = '#4c8524';
        ctx.fill();

        // وجه چپ (سایه متوسط)
        ctx.beginPath();
        ctx.moveTo(cx - r * 0.86, cy - r * 0.5);
        ctx.lineTo(cx, cy);
        ctx.lineTo(cx, cy + r);
        ctx.lineTo(cx - r * 0.86, cy + r * 0.5);
        ctx.closePath();
        ctx.fillStyle = '#6b4c34';
        ctx.fill();

        // وجه راست (سایه تیره)
        ctx.beginPath();
        ctx.moveTo(cx, cy);
        ctx.lineTo(cx + r * 0.86, cy - r * 0.5);
        ctx.lineTo(cx + r * 0.86, cy + r * 0.5);
        ctx.lineTo(cx, cy + r);
        ctx.closePath();
        ctx.fillStyle = '#533b28';
        ctx.fill();
    }

    setupControls() {
        const btnToggleRotate = document.getElementById('btn-toggle-3d-rotate');
        if (btnToggleRotate) {
            btnToggleRotate.addEventListener('click', () => {
                this.autoRotate = !this.autoRotate;
                btnToggleRotate.classList.toggle('active', this.autoRotate);
            });
        }

        const btnResetView = document.getElementById('btn-reset-3d-view');
        if (btnResetView) {
            btnResetView.addEventListener('click', () => {
                if (this.cube) {
                    this.cube.rotation.set(0.35, -0.65, 0);
                    this.camera.position.set(2.2, 1.8, 2.5);
                    this.camera.lookAt(0, 0, 0);
                }
            });
        }
    }

    createPixelTexture(source) {
        if (!THREE) return null;

        let texture;
        if (typeof source === 'string') {
            const img = new Image();
            img.src = source;
            texture = new THREE.Texture(img);
            img.onload = () => {
                texture.needsUpdate = true;
            };
        } else if (source instanceof HTMLCanvasElement || source instanceof Image) {
            texture = new THREE.CanvasTexture(source);
        }

        if (texture) {
            // جلوگیری حیاتی از مات و بلوری شدن بافت ماینکرفت
            texture.magFilter = THREE.NearestFilter;
            texture.minFilter = THREE.NearestFilter;
            texture.generateMipmaps = false;
            texture.needsUpdate = true;
        }

        return texture;
    }

    /**
     * تنظیم بافت‌های مکعب
     * textures: { top, bottom, side, front } یا یک بافت تکی
     */
    updateTextures(textures) {
        if (!this.is3D || !this.materials) return;

        // ترتیب وجوه در Three.js BoxGeometry:
        // 0: Right (+X)
        // 1: Left (-X)
        // 2: Top (+Y)
        // 3: Bottom (-Y)
        // 4: Front (+Z)
        // 5: Back (-Z)

        const topTex = textures.top || textures.all || textures.side;
        const bottomTex = textures.bottom || textures.all || textures.side;
        const sideTex = textures.side || textures.all;
        const frontTex = textures.front || textures.side || textures.all;

        const setMat = (idx, texSrc) => {
            if (!texSrc) return;
            const tex = this.createPixelTexture(texSrc);
            if (tex) {
                this.materials[idx].map = tex;
                this.materials[idx].needsUpdate = true;
            }
        };

        setMat(0, sideTex);   // Right
        setMat(1, sideTex);   // Left
        setMat(2, topTex);    // Top
        setMat(3, bottomTex); // Bottom
        setMat(4, frontTex);  // Front
        setMat(5, sideTex);   // Back
    }

    /**
     * تنظیم یک وجه خاص به صورت مستقیم
     */
    updateFace(faceKey, textureSource) {
        if (!this.is3D || !this.materials) return;

        const tex = this.createPixelTexture(textureSource);
        if (!tex) return;

        if (faceKey === 'all') {
            for (let i = 0; i < 6; i++) {
                this.materials[i].map = tex;
                this.materials[i].needsUpdate = true;
            }
        } else if (faceKey === 'top') {
            this.materials[2].map = tex;
            this.materials[2].needsUpdate = true;
        } else if (faceKey === 'bottom') {
            this.materials[3].map = tex;
            this.materials[3].needsUpdate = true;
        } else if (faceKey === 'front') {
            this.materials[4].map = tex;
            this.materials[4].needsUpdate = true;
        } else if (faceKey === 'side') {
            [0, 1, 4, 5].forEach(idx => {
                this.materials[idx].map = tex;
                this.materials[idx].needsUpdate = true;
            });
        }
    }
}

window.Block3DViewer = Block3DViewer;
