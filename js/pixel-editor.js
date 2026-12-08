/**
 * ویرایشگر پیکسلی پیشرفته برای بافت‌های ماینکرفت
 * Minecraft Pixel Art Studio Engine
 */

class PixelEditor {
    constructor(canvasId, gridOverlayId) {
        this.canvas = document.getElementById(canvasId);
        this.ctx = this.canvas.getContext('2d', { willReadFrequently: true });
        this.gridCanvas = document.getElementById(gridOverlayId);
        this.gridCtx = this.gridCanvas ? this.gridCanvas.getContext('2d') : null;

        this.resolution = 16; // 16x16, 32x32, 64x64
        this.currentColor = '#10b981';
        this.currentTool = 'pencil'; // pencil, eraser, bucket, picker, shade_light, shade_dark, line, rect
        this.showGrid = true;

        this.isDrawing = false;
        this.lastX = -1;
        this.lastY = -1;
        this.startX = -1;
        this.startY = -1;

        // تاریخچه برای Undo / Redo
        this.history = [];
        this.historyIndex = -1;
        this.maxHistory = 30;

        // پالت‌های رنگی ماینکرفتی آماده
        this.palettes = {
            minecraft: [
                '#4c8524', '#59982f', '#866043', '#5c3d26', '#737373',
                '#454545', '#e2e2e2', '#29ceb9', '#f5c52c', '#bd3324',
                '#179844', '#15101e', '#dbb065', '#224d82', '#000000', '#ffffff'
            ],
            nature: [
                '#2d5a27', '#4c8524', '#70a93c', '#98c257', '#5c3d26',
                '#866043', '#ab834a', '#d4b27a', '#ebe2ba', '#75a6c7'
            ],
            ores: [
                '#454545', '#737373', '#9c9c9c', '#e2e2e2', '#f5c52c',
                '#29ceb9', '#179844', '#df3838', '#3857db', '#7e35b7'
            ],
            nether: [
                '#471515', '#7a2222', '#b32e2e', '#e64e4e', '#3c2415',
                '#1e140d', '#2c5957', '#36a89c', '#f59e0b', '#fde047'
            ]
        };

        this.recentColors = ['#10b981', '#866043', '#737373', '#29ceb9', '#f5c52c'];

        this.init();
    }

    init() {
        this.setupEventListeners();
        this.setResolution(16);
        this.drawEmpty();
        this.saveState();
        this.renderGrid();
    }

    setResolution(res) {
        this.resolution = parseInt(res, 10);
        this.canvas.width = this.resolution;
        this.canvas.height = this.resolution;
        this.ctx.imageSmoothingEnabled = false;

        if (this.gridCanvas) {
            this.gridCanvas.width = this.canvas.clientWidth || 384;
            this.gridCanvas.height = this.canvas.clientHeight || 384;
            this.renderGrid();
        }
    }

    setupEventListeners() {
        const getCoords = (e) => {
            const rect = this.canvas.getBoundingClientRect();
            const clientX = e.touches ? e.touches[0].clientX : e.clientX;
            const clientY = e.touches ? e.touches[0].clientY : e.clientY;
            const scaleX = this.canvas.width / rect.width;
            const scaleY = this.canvas.height / rect.height;
            const x = Math.floor((clientX - rect.left) * scaleX);
            const y = Math.floor((clientY - rect.top) * scaleY);
            return {
                x: Math.max(0, Math.min(this.resolution - 1, x)),
                y: Math.max(0, Math.min(this.resolution - 1, y))
            };
        };

        const startDraw = (e) => {
            if (e.button && e.button !== 0 && !e.touches) return;
            e.preventDefault();
            this.isDrawing = true;
            const { x, y } = getCoords(e);
            this.startX = x;
            this.startY = y;
            this.lastX = x;
            this.lastY = y;

            if (this.currentTool === 'picker') {
                this.pickColor(x, y);
                this.isDrawing = false;
                return;
            }

            if (this.currentTool === 'bucket') {
                this.floodFill(x, y, this.currentColor);
                this.saveState();
                this.notifyUpdate();
                this.isDrawing = false;
                return;
            }

            if (this.currentTool !== 'line' && this.currentTool !== 'rect') {
                this.applyTool(x, y);
            }
        };

        const moveDraw = (e) => {
            if (!this.isDrawing) return;
            e.preventDefault();
            const { x, y } = getCoords(e);

            if (this.currentTool === 'pencil' || this.currentTool === 'eraser' || 
                this.currentTool === 'shade_light' || this.currentTool === 'shade_dark') {
                this.drawLine(this.lastX, this.lastY, x, y);
                this.lastX = x;
                this.lastY = y;
            }
        };

        const endDraw = (e) => {
            if (!this.isDrawing) return;
            this.isDrawing = false;

            if (this.currentTool === 'line') {
                const { x, y } = getCoords(e.changedTouches ? e.changedTouches[0] : e);
                this.drawBresenhamLine(this.startX, this.startY, x, y, this.currentColor);
            } else if (this.currentTool === 'rect') {
                const { x, y } = getCoords(e.changedTouches ? e.changedTouches[0] : e);
                this.drawRectangle(this.startX, this.startY, x, y, this.currentColor);
            }

            this.saveState();
            this.notifyUpdate();
        };

        // موس و لمس
        this.canvas.addEventListener('mousedown', startDraw);
        window.addEventListener('mousemove', moveDraw);
        window.addEventListener('mouseup', endDraw);

        this.canvas.addEventListener('touchstart', startDraw, { passive: false });
        window.addEventListener('touchmove', moveDraw, { passive: false });
        window.addEventListener('touchend', endDraw);

        // میانبرهای صفحه کلید
        window.addEventListener('keydown', (e) => {
            if (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA') return;
            if (e.ctrlKey || e.metaKey) {
                if (e.key === 'z' || e.key === 'Z') {
                    e.preventDefault();
                    if (e.shiftKey) this.redo();
                    else this.undo();
                } else if (e.key === 'y' || e.key === 'Y') {
                    e.preventDefault();
                    this.redo();
                }
            } else {
                if (e.key === 'b' || e.key === 'B') this.setTool('pencil');
                if (e.key === 'e' || e.key === 'E') this.setTool('eraser');
                if (e.key === 'g' || e.key === 'G') this.setTool('bucket');
                if (e.key === 'i' || e.key === 'I') this.setTool('picker');
            }
        });
    }

    setTool(tool) {
        this.currentTool = tool;
        document.querySelectorAll('.tool-btn').forEach(btn => {
            btn.classList.toggle('active', btn.dataset.tool === tool);
        });
    }

    setColor(hex) {
        this.currentColor = hex;
        const colorInput = document.getElementById('pixel-color-picker');
        if (colorInput) colorInput.value = hex;

        const colorHexText = document.getElementById('color-hex-display');
        if (colorHexText) colorHexText.textContent = hex.toUpperCase();

        if (!this.recentColors.includes(hex)) {
            this.recentColors.unshift(hex);
            if (this.recentColors.length > 10) this.recentColors.pop();
            this.renderRecentColors();
        }
    }

    renderRecentColors() {
        const container = document.getElementById('recent-colors-bar');
        if (!container) return;
        container.innerHTML = '';
        this.recentColors.forEach(color => {
            const swatch = document.createElement('div');
            swatch.className = 'color-swatch';
            swatch.style.backgroundColor = color;
            swatch.title = color;
            swatch.addEventListener('click', () => this.setColor(color));
            container.appendChild(swatch);
        });
    }

    applyTool(x, y) {
        if (this.currentTool === 'pencil') {
            this.setPixel(x, y, this.currentColor);
        } else if (this.currentTool === 'eraser') {
            this.clearPixel(x, y);
        } else if (this.currentTool === 'shade_light') {
            this.shadePixel(x, y, 20);
        } else if (this.currentTool === 'shade_dark') {
            this.shadePixel(x, y, -20);
        }
    }

    setPixel(x, y, color) {
        this.ctx.fillStyle = color;
        this.ctx.fillRect(x, y, 1, 1);
    }

    clearPixel(x, y) {
        this.ctx.clearRect(x, y, 1, 1);
    }

    shadePixel(x, y, delta) {
        const p = this.ctx.getImageData(x, y, 1, 1).data;
        if (p[3] === 0) return;
        const r = Math.min(255, Math.max(0, p[0] + delta));
        const g = Math.min(255, Math.max(0, p[1] + delta));
        const b = Math.min(255, Math.max(0, p[2] + delta));
        this.setPixel(x, y, `rgba(${r},${g},${b},${p[3] / 255})`);
    }

    pickColor(x, y) {
        const p = this.ctx.getImageData(x, y, 1, 1).data;
        if (p[3] === 0) return;
        const hex = '#' + ((1 << 24) + (p[0] << 16) + (p[1] << 8) + p[2]).toString(16).slice(1);
        this.setColor(hex);
        this.setTool('pencil');
    }

    drawLine(x0, y0, x1, y1) {
        const dx = Math.abs(x1 - x0);
        const dy = Math.abs(y1 - y0);
        const sx = (x0 < x1) ? 1 : -1;
        const sy = (y0 < y1) ? 1 : -1;
        let err = dx - dy;

        while (true) {
            this.applyTool(x0, y0);
            if (x0 === x1 && y0 === y1) break;
            const e2 = 2 * err;
            if (e2 > -dy) { err -= dy; x0 += sx; }
            if (e2 < dx) { err += dx; y0 += sy; }
        }
    }

    drawBresenhamLine(x0, y0, x1, y1, color) {
        const dx = Math.abs(x1 - x0);
        const dy = Math.abs(y1 - y0);
        const sx = (x0 < x1) ? 1 : -1;
        const sy = (y0 < y1) ? 1 : -1;
        let err = dx - dy;

        while (true) {
            this.setPixel(x0, y0, color);
            if (x0 === x1 && y0 === y1) break;
            const e2 = 2 * err;
            if (e2 > -dy) { err -= dy; x0 += sx; }
            if (e2 < dx) { err += dx; y0 += sy; }
        }
    }

    drawRectangle(x0, y0, x1, y1, color) {
        const minX = Math.min(x0, x1);
        const maxX = Math.max(x0, x1);
        const minY = Math.min(y0, y1);
        const maxY = Math.max(y0, y1);

        for (let x = minX; x <= maxX; x++) {
            this.setPixel(x, minY, color);
            this.setPixel(x, maxY, color);
        }
        for (let y = minY; y <= maxY; y++) {
            this.setPixel(minX, y, color);
            this.setPixel(maxX, y, color);
        }
    }

    floodFill(startX, startY, fillColor) {
        const imgData = this.ctx.getImageData(0, 0, this.resolution, this.resolution);
        const data = imgData.data;

        const targetIdx = (startY * this.resolution + startX) * 4;
        const targetR = data[targetIdx];
        const targetG = data[targetIdx + 1];
        const targetB = data[targetIdx + 2];
        const targetA = data[targetIdx + 3];

        // تبدیل رنگ پر کردن به RGBA
        const temp = document.createElement('div');
        temp.style.color = fillColor;
        document.body.appendChild(temp);
        const rgbStr = window.getComputedStyle(temp).color;
        document.body.removeChild(temp);
        const match = rgbStr.match(/\d+/g);
        const fillR = parseInt(match[0], 10);
        const fillG = parseInt(match[1], 10);
        const fillB = parseInt(match[2], 10);
        const fillA = 255;

        if (targetR === fillR && targetG === fillG && targetB === fillB && targetA === fillA) return;

        const matchTarget = (idx) => {
            return data[idx] === targetR &&
                   data[idx + 1] === targetG &&
                   data[idx + 2] === targetB &&
                   data[idx + 3] === targetA;
        };

        const queue = [[startX, startY]];
        const visited = new Uint8Array(this.resolution * this.resolution);

        while (queue.length > 0) {
            const [cx, cy] = queue.pop();
            const pos = cy * this.resolution + cx;
            const idx = pos * 4;

            if (visited[pos]) continue;
            visited[pos] = 1;

            if (matchTarget(idx)) {
                data[idx] = fillR;
                data[idx + 1] = fillG;
                data[idx + 2] = fillB;
                data[idx + 3] = fillA;

                if (cx > 0) queue.push([cx - 1, cy]);
                if (cx < this.resolution - 1) queue.push([cx + 1, cy]);
                if (cy > 0) queue.push([cx, cy - 1]);
                if (cy < this.resolution - 1) queue.push([cx, cy + 1]);
            }
        }

        this.ctx.putImageData(imgData, 0, 0);
    }

    drawEmpty() {
        this.ctx.clearRect(0, 0, this.resolution, this.resolution);
        this.ctx.fillStyle = '#866043'; // رنگ خاکستری یا خاکی اولیه
        this.ctx.fillRect(0, 0, this.resolution, this.resolution);
    }

    renderGrid() {
        if (!this.gridCanvas || !this.gridCtx) return;
        const w = this.gridCanvas.width;
        const h = this.gridCanvas.height;
        this.gridCtx.clearRect(0, 0, w, h);

        if (!this.showGrid) return;

        const cellW = w / this.resolution;
        const cellH = h / this.resolution;

        this.gridCtx.strokeStyle = 'rgba(255, 255, 255, 0.12)';
        this.gridCtx.lineWidth = 1;
        this.gridCtx.beginPath();

        for (let i = 0; i <= this.resolution; i++) {
            const x = Math.round(i * cellW) + 0.5;
            this.gridCtx.moveTo(x, 0);
            this.gridCtx.lineTo(x, h);

            const y = Math.round(i * cellH) + 0.5;
            this.gridCtx.moveTo(0, y);
            this.gridCtx.lineTo(w, y);
        }
        this.gridCtx.stroke();
    }

    toggleGrid() {
        this.showGrid = !this.showGrid;
        this.renderGrid();
        return this.showGrid;
    }

    saveState() {
        const state = this.ctx.getImageData(0, 0, this.resolution, this.resolution);
        // اگر تغییراتی پس از ایندکس فعلی باشد، حذف می‌شوند
        if (this.historyIndex < this.history.length - 1) {
            this.history = this.history.slice(0, this.historyIndex + 1);
        }
        this.history.push(state);
        if (this.history.length > this.maxHistory) {
            this.history.shift();
        } else {
            this.historyIndex++;
        }
        this.updateUndoRedoUI();
    }

    undo() {
        if (this.historyIndex > 0) {
            this.historyIndex--;
            this.ctx.putImageData(this.history[this.historyIndex], 0, 0);
            this.updateUndoRedoUI();
            this.notifyUpdate();
        }
    }

    redo() {
        if (this.historyIndex < this.history.length - 1) {
            this.historyIndex++;
            this.ctx.putImageData(this.history[this.historyIndex], 0, 0);
            this.updateUndoRedoUI();
            this.notifyUpdate();
        }
    }

    updateUndoRedoUI() {
        const undoBtn = document.getElementById('btn-undo');
        const redoBtn = document.getElementById('btn-redo');
        if (undoBtn) undoBtn.disabled = this.historyIndex <= 0;
        if (redoBtn) redoBtn.disabled = this.historyIndex >= this.history.length - 1;
    }

    flipHorizontal() {
        const imgData = this.ctx.getImageData(0, 0, this.resolution, this.resolution);
        const data = imgData.data;
        const res = this.resolution;
        const half = Math.floor(res / 2);

        for (let y = 0; y < res; y++) {
            for (let x = 0; x < half; x++) {
                const i1 = (y * res + x) * 4;
                const i2 = (y * res + (res - 1 - x)) * 4;
                for (let k = 0; k < 4; k++) {
                    const temp = data[i1 + k];
                    data[i1 + k] = data[i2 + k];
                    data[i2 + k] = temp;
                }
            }
        }
        this.ctx.putImageData(imgData, 0, 0);
        this.saveState();
        this.notifyUpdate();
    }

    flipVertical() {
        const imgData = this.ctx.getImageData(0, 0, this.resolution, this.resolution);
        const data = imgData.data;
        const res = this.resolution;
        const half = Math.floor(res / 2);

        for (let y = 0; y < half; y++) {
            for (let x = 0; x < res; x++) {
                const i1 = (y * res + x) * 4;
                const i2 = ((res - 1 - y) * res + x) * 4;
                for (let k = 0; k < 4; k++) {
                    const temp = data[i1 + k];
                    data[i1 + k] = data[i2 + k];
                    data[i2 + k] = temp;
                }
            }
        }
        this.ctx.putImageData(imgData, 0, 0);
        this.saveState();
        this.notifyUpdate();
    }

    clear() {
        this.ctx.clearRect(0, 0, this.resolution, this.resolution);
        this.saveState();
        this.notifyUpdate();
    }

    loadFromCanvas(sourceCanvas) {
        this.setResolution(sourceCanvas.width);
        this.ctx.clearRect(0, 0, this.resolution, this.resolution);
        this.ctx.drawImage(sourceCanvas, 0, 0);
        this.saveState();
        this.notifyUpdate();
    }

    loadFromDataURL(dataUrl) {
        const img = new Image();
        img.onload = () => {
            const size = img.width || 16;
            this.setResolution(size);
            this.ctx.clearRect(0, 0, this.resolution, this.resolution);
            this.ctx.drawImage(img, 0, 0);
            this.saveState();
            this.notifyUpdate();
        };
        img.src = dataUrl;
    }

    toDataURL() {
        return this.canvas.toDataURL('image/png');
    }

    notifyUpdate() {
        if (this.onUpdateCallback) {
            this.onUpdateCallback(this.toDataURL());
        }
    }

    onUpdate(cb) {
        this.onUpdateCallback = cb;
    }
}

window.PixelEditor = PixelEditor;
