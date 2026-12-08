/**
 * موتور تبدیل هوشمند عکس به بافت ماینکرفت
 * Smart Photo to Minecraft Block Texture Converter
 */

class ImageConverter {
    constructor() {
        this.originalImage = null;
        this.targetSize = 16; // 16x16, 32x32, 64x64
        this.brightness = 0;   // -100 to 100
        this.contrast = 0;     // -100 to 100
        this.saturation = 0;   // -100 to 100
        this.method = 'nearest'; // 'nearest', 'bilinear', 'dither', 'quantize'
        this.paletteSize = 32;

        this.outputCanvas = document.createElement('canvas');
        this.outputCtx = this.outputCanvas.getContext('2d', { willReadFrequently: true });
        this.outputCtx.imageSmoothingEnabled = false;

        this.previewCanvas = document.getElementById('converter-preview-canvas');
        this.previewCtx = this.previewCanvas ? this.previewCanvas.getContext('2d') : null;
        if (this.previewCtx) {
            this.previewCtx.imageSmoothingEnabled = false;
        }

        this.setupUI();
    }

    setupUI() {
        const fileInput = document.getElementById('photo-file-input');
        const dropZone = document.getElementById('photo-drop-zone');

        if (fileInput) {
            fileInput.addEventListener('change', (e) => {
                const file = e.target.files[0];
                if (file) this.loadFile(file);
            });
        }

        if (dropZone) {
            dropZone.addEventListener('dragover', (e) => {
                e.preventDefault();
                dropZone.classList.add('drag-active');
            });
            dropZone.addEventListener('dragleave', () => {
                dropZone.classList.remove('drag-active');
            });
            dropZone.addEventListener('drop', (e) => {
                e.preventDefault();
                dropZone.classList.remove('drag-active');
                if (e.dataTransfer.files.length > 0) {
                    this.loadFile(e.dataTransfer.files[0]);
                }
            });
            dropZone.addEventListener('click', () => {
                if (fileInput) fileInput.click();
            });
        }

        // اسلایدرهای تنظیم نور، کنتراست و اشباع
        const bindSlider = (id, prop, displayId, suffix = '') => {
            const el = document.getElementById(id);
            const disp = document.getElementById(displayId);
            if (el) {
                el.addEventListener('input', (e) => {
                    this[prop] = parseFloat(e.target.value);
                    if (disp) disp.textContent = (this[prop] > 0 ? '+' : '') + this[prop] + suffix;
                    this.process();
                });
            }
        };

        bindSlider('slider-brightness', 'brightness', 'val-brightness', '%');
        bindSlider('slider-contrast', 'contrast', 'val-contrast', '%');
        bindSlider('slider-saturation', 'saturation', 'val-saturation', '%');

        // انتخاب الگوریتم پیکسل‌سازی
        const methodSelect = document.getElementById('select-pixel-method');
        if (methodSelect) {
            methodSelect.addEventListener('change', (e) => {
                this.method = e.target.value;
                this.process();
            });
        }

        // انتخاب رزولوشن
        const resRadios = document.querySelectorAll('input[name="convert-res"]');
        resRadios.forEach(radio => {
            radio.addEventListener('change', (e) => {
                this.targetSize = parseInt(e.target.value, 10);
                this.process();
            });
        });

        // دکمه ریست تنظیمات عکس
        const btnReset = document.getElementById('btn-reset-filters');
        if (btnReset) {
            btnReset.addEventListener('click', () => {
                this.brightness = 0;
                this.contrast = 0;
                this.saturation = 0;
                ['slider-brightness', 'slider-contrast', 'slider-saturation'].forEach(id => {
                    const el = document.getElementById(id);
                    if (el) el.value = 0;
                });
                ['val-brightness', 'val-contrast', 'val-saturation'].forEach(id => {
                    const el = document.getElementById(id);
                    if (el) el.textContent = '0%';
                });
                this.process();
            });
        }
    }

    loadFile(file) {
        if (!file.type.startsWith('image/')) {
            alert('لطفاً یک فایل تصویری معتبر (JPG, PNG, WebP) انتخاب کنید.');
            return;
        }

        const reader = new FileReader();
        reader.onload = (e) => {
            const img = new Image();
            img.onload = () => {
                this.originalImage = img;
                const dropPrompt = document.getElementById('drop-prompt');
                const dropPreview = document.getElementById('drop-image-preview');
                if (dropPrompt) dropPrompt.classList.add('hidden');
                if (dropPreview) {
                    dropPreview.classList.remove('hidden');
                    dropPreview.src = e.target.result;
                }
                const filenameElem = document.getElementById('photo-filename');
                if (filenameElem) filenameElem.textContent = file.name;

                this.process();
            };
            img.src = e.target.result;
        };
        reader.readAsDataURL(file);
    }

    loadSample(url, name = 'عکس نمونه') {
        const img = new Image();
        img.crossOrigin = 'anonymous';
        img.onload = () => {
            this.originalImage = img;
            const dropPrompt = document.getElementById('drop-prompt');
            const dropPreview = document.getElementById('drop-image-preview');
            if (dropPrompt) dropPrompt.classList.add('hidden');
            if (dropPreview) {
                dropPreview.classList.remove('hidden');
                dropPreview.src = url;
            }
            const filenameElem = document.getElementById('photo-filename');
            if (filenameElem) filenameElem.textContent = name;
            this.process();
        };
        img.src = url;
    }

    process() {
        if (!this.originalImage) return;

        const size = this.targetSize;
        this.outputCanvas.width = size;
        this.outputCanvas.height = size;

        // مرحله ۱: برش مربعی از مرکز تصویر و تغییر اندازه به سایز هدف
        const img = this.originalImage;
        const minDim = Math.min(img.naturalWidth || img.width, img.naturalHeight || img.height);
        const sx = ((img.naturalWidth || img.width) - minDim) / 2;
        const sy = ((img.naturalHeight || img.height) - minDim) / 2;

        const tempCanvas = document.createElement('canvas');
        tempCanvas.width = size;
        tempCanvas.height = size;
        const tempCtx = tempCanvas.getContext('2d');
        tempCtx.imageSmoothingEnabled = (this.method === 'bilinear');

        tempCtx.drawImage(img, sx, sy, minDim, minDim, 0, 0, size, size);

        const imgData = tempCtx.getImageData(0, 0, size, size);
        const data = imgData.data;

        // مرحله ۲: اعمال فیلترهای روشنایی، کنتراست و اشباع
        const b = this.brightness * 2.55; // -255 to 255
        const c = this.contrast;          // -100 to 100
        const factor = (259 * (c + 255)) / (255 * (259 - c));
        const sat = (this.saturation + 100) / 100; // 0 to 2

        for (let i = 0; i < data.length; i += 4) {
            let r = data[i];
            let g = data[i + 1];
            let b_ch = data[i + 2];

            // روشنایی
            r += b;
            g += b;
            b_ch += b;

            // کنتراست
            r = factor * (r - 128) + 128;
            g = factor * (g - 128) + 128;
            b_ch = factor * (b_ch - 128) + 128;

            // اشباع رنگ (Saturation)
            const gray = 0.2989 * r + 0.5870 * g + 0.1140 * b_ch;
            r = gray + sat * (r - gray);
            g = gray + sat * (g - gray);
            b_ch = gray + sat * (b_ch - gray);

            data[i] = Math.min(255, Math.max(0, Math.round(r)));
            data[i + 1] = Math.min(255, Math.max(0, Math.round(g)));
            data[i + 2] = Math.min(255, Math.max(0, Math.round(b_ch)));
        }

        // مرحله ۳: الگوریتم دیترینگ فلوید-اشتاینبرگ اگر انتخاب شده باشد
        if (this.method === 'dither') {
            this.applyFloydSteinberg(data, size);
        } else if (this.method === 'quantize') {
            this.applyQuantize(data, 16);
        }

        this.outputCtx.putImageData(imgData, 0, 0);

        // به‌روزرسانی پیش‌نمایش در صفحه
        this.renderPreview();

        if (this.onProcessCallback) {
            this.onProcessCallback(this.outputCanvas);
        }
    }

    applyFloydSteinberg(data, size) {
        // پالت ۱۶ رنگی فشرده برای اثر رترو ماینکرفت
        const step = 64;
        const quant = (val) => Math.min(255, Math.max(0, Math.round(val / step) * step));

        for (let y = 0; y < size; y++) {
            for (let x = 0; x < size; x++) {
                const idx = (y * size + x) * 4;

                const oldR = data[idx];
                const oldG = data[idx + 1];
                const oldB = data[idx + 2];

                const newR = quant(oldR);
                const newG = quant(oldG);
                const newB = quant(oldB);

                data[idx] = newR;
                data[idx + 1] = newG;
                data[idx + 2] = newB;

                const errR = oldR - newR;
                const errG = oldG - newG;
                const errB = oldB - newB;

                const distribute = (nx, ny, factor) => {
                    if (nx >= 0 && nx < size && ny >= 0 && ny < size) {
                        const nIdx = (ny * size + nx) * 4;
                        data[nIdx] = Math.min(255, Math.max(0, data[nIdx] + errR * factor));
                        data[nIdx + 1] = Math.min(255, Math.max(0, data[nIdx + 1] + errG * factor));
                        data[nIdx + 2] = Math.min(255, Math.max(0, data[nIdx + 2] + errB * factor));
                    }
                };

                distribute(x + 1, y, 7 / 16);
                distribute(x - 1, y + 1, 3 / 16);
                distribute(x, y + 1, 5 / 16);
                distribute(x + 1, y + 1, 1 / 16);
            }
        }
    }

    applyQuantize(data, levels = 16) {
        const step = 256 / levels;
        for (let i = 0; i < data.length; i += 4) {
            data[i] = Math.floor(data[i] / step) * step + (step / 2);
            data[i + 1] = Math.floor(data[i + 1] / step) * step + (step / 2);
            data[i + 2] = Math.floor(data[i + 2] / step) * step + (step / 2);
        }
    }

    renderPreview() {
        if (!this.previewCanvas || !this.previewCtx) return;
        const w = this.previewCanvas.width;
        const h = this.previewCanvas.height;
        this.previewCtx.clearRect(0, 0, w, h);
        this.previewCtx.imageSmoothingEnabled = false;
        this.previewCtx.drawImage(this.outputCanvas, 0, 0, w, h);
    }

    getCanvas() {
        return this.outputCanvas;
    }

    getDataURL() {
        return this.outputCanvas.toDataURL('image/png');
    }

    onProcess(callback) {
        this.onProcessCallback = callback;
    }
}

window.ImageConverter = ImageConverter;
