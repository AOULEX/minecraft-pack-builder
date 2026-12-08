/**
 * کنترلر اصلی برنامه سازنده ریدورس‌پک ماینکرفت
 * Main Application Orchestrator & State Manager
 */

class MinecraftPackApp {
    constructor() {
        this.currentStep = 1;

        // اطلاعات کلی ریدورس‌پک
        this.packInfo = {
            name: 'پک فوق‌العاده من (My Awesome Pack)',
            description: 'ساخته شده با ماینکرفت پک میکر 🎮 | Custom Resource Pack',
            format: 34,
            versionLabel: 'Minecraft 1.21 - 1.21.x',
            logoDataURL: ''
        };

        // حافظه بافت‌ها: کلید بافت => DataURL
        this.textures = {};
        // کلیدهایی که توسط کاربر ویرایش شده‌اند
        this.modifiedKeys = new Set();

        // بلاک و وجه فعال برای ویرایش
        this.activeBlock = null;
        this.activeFace = 'all'; // 'all', 'top', 'side', 'bottom', 'front'
        this.currentFilter = 'all';
        this.searchQuery = '';

        // موتورهای زیرسیستم
        this.pixelEditor = null;
        this.imageConverter = null;
        this.blockViewer = null;

        this.init();
    }

    async init() {
        this.setupNavigation();
        this.setupPackInfoForm();
        this.setupBlocksList();
        this.setupStudio();
        this.setupExportSection();

        // بارگذاری و تولید بافت‌های پیش‌فرض
        this.generateDefaultTextures();

        // تولید لوگوی پیش‌فرض
        this.setDefaultPackLogo();

        // تنظیم اولین بلاک به عنوان پیش‌فرض
        if (window.DEFAULT_BLOCKS && window.DEFAULT_BLOCKS.length > 0) {
            this.selectBlock(window.DEFAULT_BLOCKS[0].id);
        }

        // بارگذاری از حافظه محلی در صورت وجود
        this.loadFromLocalStorage();

        this.updateStats();
    }

    // ==========================================
    // ۱. مدیریت مراحل ویزارد (Wizard Navigation)
    // ==========================================
    setupNavigation() {
        const stepButtons = document.querySelectorAll('.wizard-step-btn');
        stepButtons.forEach(btn => {
            btn.addEventListener('click', () => {
                const step = parseInt(btn.dataset.step, 10);
                this.goToStep(step);
            });
        });

        // دکمه‌های «مرحله بعد» و «مرحله قبل»
        document.querySelectorAll('.btn-next-step').forEach(btn => {
            btn.addEventListener('click', () => {
                this.goToStep(this.currentStep + 1);
            });
        });

        document.querySelectorAll('.btn-prev-step').forEach(btn => {
            btn.addEventListener('click', () => {
                this.goToStep(this.currentStep - 1);
            });
        });
    }

    goToStep(step) {
        if (step < 1 || step > 4) return;
        this.currentStep = step;

        // تغییر کلاس active در تب‌های بالای صفحه
        document.querySelectorAll('.wizard-step-btn').forEach(btn => {
            const s = parseInt(btn.dataset.step, 10);
            btn.classList.toggle('active', s === step);
            btn.classList.toggle('completed', s < step);
        });

        // نمایش محتوای مرحله مربوطه
        document.querySelectorAll('.wizard-pane').forEach(pane => {
            pane.classList.toggle('active', parseInt(pane.dataset.step, 10) === step);
        });

        // اسکرول نرم به بالا
        window.scrollTo({ top: 0, behavior: 'smooth' });

        // عملیات اختصاصی هر مرحله
        if (step === 2) {
            this.renderBlocksGrid();
        } else if (step === 3) {
            this.refreshStudioView();
        } else if (step === 4) {
            this.refreshExportSummary();
        }
    }

    // ==========================================
    // ۲. مرحله ۱: اطلاعات و لوگوی ریدورس‌پک
    // ==========================================
    setupPackInfoForm() {
        const nameInput = document.getElementById('input-pack-name');
        const descInput = document.getElementById('input-pack-desc');
        const versionSelect = document.getElementById('select-pack-version');
        const logoInput = document.getElementById('input-pack-logo');
        const logoPreview = document.getElementById('pack-logo-preview');
        const mcMenuName = document.getElementById('mc-menu-pack-name');
        const mcMenuDesc = document.getElementById('mc-menu-pack-desc');

        // بارگذاری لیست نسخه‌ها
        if (versionSelect && window.MC_VERSIONS) {
            versionSelect.innerHTML = '';
            window.MC_VERSIONS.forEach(v => {
                const opt = document.createElement('option');
                opt.value = v.format;
                opt.textContent = `${v.label} (Pack Format ${v.format})`;
                if (v.format === 34) opt.selected = true;
                versionSelect.appendChild(opt);
            });
        }

        // سینک نام و توضیحات با پیش‌نمایش ماینکرفت
        if (nameInput) {
            nameInput.value = this.packInfo.name;
            nameInput.addEventListener('input', (e) => {
                this.packInfo.name = e.target.value || 'Custom Pack';
                if (mcMenuName) mcMenuName.textContent = this.packInfo.name;
                this.saveToLocalStorage();
            });
        }

        if (descInput) {
            descInput.value = this.packInfo.description;
            descInput.addEventListener('input', (e) => {
                this.packInfo.description = e.target.value;
                if (mcMenuDesc) mcMenuDesc.textContent = this.packInfo.description;
                this.saveToLocalStorage();
            });
        }

        if (versionSelect) {
            versionSelect.addEventListener('change', (e) => {
                this.packInfo.format = parseInt(e.target.value, 10);
                const selected = window.MC_VERSIONS.find(v => v.format === this.packInfo.format);
                this.packInfo.versionLabel = selected ? selected.label : `Format ${this.packInfo.format}`;
                const formatBadge = document.getElementById('pack-format-badge');
                if (formatBadge) formatBadge.textContent = `Format ${this.packInfo.format}`;
                this.saveToLocalStorage();
            });
        }

        // آپلود لوگوی دلخواه
        if (logoInput) {
            logoInput.addEventListener('change', (e) => {
                const file = e.target.files[0];
                if (file) {
                    const reader = new FileReader();
                    reader.onload = (ev) => {
                        this.setPackLogo(ev.target.result);
                    };
                    reader.readAsDataURL(file);
                }
            });
        }

        // لوگوی نمونه
        const btnDefaultLogo = document.getElementById('btn-default-logo');
        if (btnDefaultLogo) {
            btnDefaultLogo.addEventListener('click', () => {
                this.setDefaultPackLogo();
            });
        }
    }

    setDefaultPackLogo() {
        const logoUrl = window.TextureGenerator.generatePackLogo(this.packInfo.name, 64);
        this.setPackLogo(logoUrl);
    }

    setPackLogo(dataURL) {
        this.packInfo.logoDataURL = dataURL;
        const logoPreview = document.getElementById('pack-logo-preview');
        const mcMenuLogo = document.getElementById('mc-menu-pack-logo');
        if (logoPreview) logoPreview.src = dataURL;
        if (mcMenuLogo) mcMenuLogo.src = dataURL;
        this.saveToLocalStorage();
    }

    // ==========================================
    // ۳. مرحله ۲: انتخاب و مدیریت بلاک‌ها
    // ==========================================
    setupBlocksList() {
        // فیلترهای دسته‌بندی
        document.querySelectorAll('.block-filter-pill').forEach(pill => {
            pill.addEventListener('click', () => {
                document.querySelectorAll('.block-filter-pill').forEach(p => p.classList.remove('active'));
                pill.classList.add('active');
                this.currentFilter = pill.dataset.category;
                this.renderBlocksGrid();
            });
        });

        // جستجو در بلاک‌ها
        const searchInput = document.getElementById('input-search-blocks');
        if (searchInput) {
            searchInput.addEventListener('input', (e) => {
                this.searchQuery = e.target.value.toLowerCase().trim();
                this.renderBlocksGrid();
            });
        }

        // دکمه افزودن بلاک یا بافت سفارشی جدید
        const btnAddCustom = document.getElementById('btn-add-custom-block');
        if (btnAddCustom) {
            btnAddCustom.addEventListener('click', () => {
                this.promptAddCustomBlock();
            });
        }
    }

    renderBlocksGrid() {
        const grid = document.getElementById('blocks-grid');
        if (!grid) return;
        grid.innerHTML = '';

        const filtered = window.DEFAULT_BLOCKS.filter(b => {
            const matchesCategory = (this.currentFilter === 'all' || b.category === this.currentFilter);
            const matchesSearch = (!this.searchQuery || 
                b.name.toLowerCase().includes(this.searchQuery) || 
                b.faName.toLowerCase().includes(this.searchQuery) ||
                b.id.toLowerCase().includes(this.searchQuery));
            return matchesCategory && matchesSearch;
        });

        if (filtered.length === 0) {
            grid.innerHTML = `<div class="empty-state">هیچ بلاکی با این مشخصات یافت نشد! 🔍</div>`;
            return;
        }

        filtered.forEach(b => {
            const card = document.createElement('div');
            card.className = `block-card ${this.activeBlock && this.activeBlock.id === b.id ? 'active' : ''}`;
            
            // بررسی آیا این بلاک ویرایش شده یا نه
            const isModified = this.isBlockModified(b);
            if (isModified) card.classList.add('modified');

            // دریافت تصویر پیش‌نمایش وجه اصلی بلاک
            const previewTexture = this.getBlockPrimaryTextureURL(b);

            card.innerHTML = `
                <div class="block-preview-box">
                    <img src="${previewTexture}" alt="${b.name}" class="pixelated-img" />
                    ${isModified ? '<span class="modified-badge" title="سفارشی شده">✓ کاستوم</span>' : ''}
                </div>
                <div class="block-card-info">
                    <div class="block-card-fa-name">${b.faName}</div>
                    <div class="block-card-en-name">${b.name}</div>
                    <div class="block-card-id">${b.id}</div>
                </div>
                <button class="btn-card-edit" title="ویرایش و اعمال عکس روی این بلاک">
                    🎨 طراحی / عکس
                </button>
            `;

            card.addEventListener('click', () => {
                this.selectBlock(b.id);
                this.goToStep(3); // هدایت به استودیو
            });

            grid.appendChild(card);
        });
    }

    isBlockModified(block) {
        if (!block || !block.faces) return false;
        return Object.values(block.faces).some(key => this.modifiedKeys.has(key));
    }

    getBlockPrimaryTextureURL(block) {
        if (!block || !block.faces) return '';
        const key = block.faces.top || block.faces.all || block.faces.side || Object.values(block.faces)[0];
        return this.textures[key] || '';
    }

    selectBlock(blockId) {
        const found = window.DEFAULT_BLOCKS.find(b => b.id === blockId);
        if (!found) return;

        this.activeBlock = found;
        this.activeFace = 'all';

        // به‌روزرسانی UI هدر استودیو
        const studioBlockName = document.getElementById('studio-block-name');
        const studioBlockId = document.getElementById('studio-block-id');
        const studioBlockIcon = document.getElementById('studio-block-icon');

        if (studioBlockName) studioBlockName.textContent = found.faName;
        if (studioBlockId) studioBlockId.textContent = `${found.name} (${found.id})`;
        if (studioBlockIcon) studioBlockIcon.textContent = found.icon || '🧱';

        this.renderFaceSelector();
        this.syncBlockTexturesToViewer();
        this.loadActiveTextureIntoPixelEditor();
    }

    renderFaceSelector() {
        const selectorContainer = document.getElementById('face-selector-container');
        if (!selectorContainer || !this.activeBlock) return;
        selectorContainer.innerHTML = '';

        const faces = this.activeBlock.faces;
        const availableOptions = [];

        if (faces.all) {
            availableOptions.push({ key: 'all', label: 'همه وجه‌ها (یکپارچه)' });
        } else {
            availableOptions.push({ key: 'all', label: 'همه وجه‌ها' });
            if (faces.top) availableOptions.push({ key: 'top', label: 'وجه بالایی (Top)' });
            if (faces.side) availableOptions.push({ key: 'side', label: 'وجه‌های جانبی (Side)' });
            if (faces.front) availableOptions.push({ key: 'front', label: 'وجه جلویی (Front)' });
            if (faces.bottom) availableOptions.push({ key: 'bottom', label: 'وجه پایینی (Bottom)' });
        }

        availableOptions.forEach(opt => {
            const btn = document.createElement('button');
            btn.className = `face-pill-btn ${this.activeFace === opt.key ? 'active' : ''}`;
            btn.textContent = opt.label;
            btn.addEventListener('click', () => {
                document.querySelectorAll('.face-pill-btn').forEach(b => b.classList.remove('active'));
                btn.classList.add('active');
                this.activeFace = opt.key;
                this.loadActiveTextureIntoPixelEditor();
            });
            selectorContainer.appendChild(btn);
        });
    }

    getActiveTextureKey() {
        if (!this.activeBlock) return 'stone';
        const f = this.activeBlock.faces;
        if (this.activeFace === 'all') {
            return f.all || f.top || f.side || Object.values(f)[0];
        }
        return f[this.activeFace] || f.all || f.top || f.side;
    }

    promptAddCustomBlock() {
        const name = prompt('نام بلاک یا بافت مورد نظرتان را وارد کنید:\n(مثال: my_custom_block یا diamond_sword)');
        if (!name) return;
        const cleanId = name.trim().toLowerCase().replace(/[^a-z0-9_]/g, '_');
        
        const newBlock = {
            id: cleanId,
            name: cleanId,
            faName: `بافت سفارشی (${cleanId})`,
            category: 'natural',
            icon: '✨',
            faces: { all: cleanId },
            description: 'بافت سفارشی افزوده شده توسط کاربر'
        };

        window.DEFAULT_BLOCKS.unshift(newBlock);

        // تولید بافت اولیه
        const canvas = window.TextureGenerator.generate('unknown', 16);
        this.textures[cleanId] = canvas.toDataURL('image/png');
        this.modifiedKeys.add(cleanId);

        this.renderBlocksGrid();
        this.selectBlock(cleanId);
        this.goToStep(3);
    }

    // ==========================================
    // ۴. مرحله ۳: استودیوی طراحی و عکس روی بلاک
    // ==========================================
    setupStudio() {
        // ۱. ایجاد ادیتور پیکسلی
        this.pixelEditor = new window.PixelEditor('pixel-canvas', 'pixel-grid-canvas');
        this.pixelEditor.onUpdate((dataURL) => {
            this.handlePixelEditorUpdate(dataURL);
        });

        // ۲. ایجاد موتور تبدیل تصویر
        this.imageConverter = new window.ImageConverter();

        // ۳. ایجاد ویوور ۳ بعدی
        this.blockViewer = new window.Block3DViewer('block-3d-container');

        // سوییچ بین تب‌های استودیو: «طراحی پیکسلی» و «عکس روی بلاک»
        document.querySelectorAll('.studio-tab-btn').forEach(btn => {
            btn.addEventListener('click', () => {
                document.querySelectorAll('.studio-tab-btn').forEach(b => b.classList.remove('active'));
                btn.classList.add('active');
                const tab = btn.dataset.tab;
                document.querySelectorAll('.studio-tab-content').forEach(c => {
                    c.classList.toggle('active', c.dataset.tab === tab);
                });
            });
        });

        // دکمه‌های ادیتور پیکسلی
        const bindTool = (id, tool) => {
            const btn = document.getElementById(id);
            if (btn) {
                btn.addEventListener('click', () => this.pixelEditor.setTool(tool));
            }
        };

        bindTool('tool-pencil', 'pencil');
        bindTool('tool-eraser', 'eraser');
        bindTool('tool-bucket', 'bucket');
        bindTool('tool-picker', 'picker');
        bindTool('tool-shade-light', 'shade_light');
        bindTool('tool-shade-dark', 'shade_dark');
        bindTool('tool-line', 'line');
        bindTool('tool-rect', 'rect');

        const btnUndo = document.getElementById('btn-undo');
        const btnRedo = document.getElementById('btn-redo');
        if (btnUndo) btnUndo.addEventListener('click', () => this.pixelEditor.undo());
        if (btnRedo) btnRedo.addEventListener('click', () => this.pixelEditor.redo());

        const btnGrid = document.getElementById('btn-toggle-grid');
        if (btnGrid) {
            btnGrid.addEventListener('click', () => {
                const on = this.pixelEditor.toggleGrid();
                btnGrid.classList.toggle('active', on);
            });
        }

        const btnFlipH = document.getElementById('btn-flip-h');
        const btnFlipV = document.getElementById('btn-flip-v');
        if (btnFlipH) btnFlipH.addEventListener('click', () => this.pixelEditor.flipHorizontal());
        if (btnFlipV) btnFlipV.addEventListener('click', () => this.pixelEditor.flipVertical());

        const btnClear = document.getElementById('btn-clear-canvas');
        if (btnClear) {
            btnClear.addEventListener('click', () => {
                if (confirm('آیا از پاک کردن کامل این بافت اطمینان دارید؟')) {
                    this.pixelEditor.clear();
                }
            });
        }

        // پالت‌های رنگی
        this.renderPalettes();

        const colorInput = document.getElementById('pixel-color-picker');
        if (colorInput) {
            colorInput.addEventListener('input', (e) => {
                this.pixelEditor.setColor(e.target.value);
            });
        }

        // ===============================================
        // بخش بسیار مهم: اعمال عکس تبدیل شده روی بلاک!
        // ===============================================
        const btnApplyPhotoToBlock = document.getElementById('btn-apply-photo-to-block');
        if (btnApplyPhotoToBlock) {
            btnApplyPhotoToBlock.addEventListener('click', () => {
                this.applyConvertedPhotoToBlock();
            });
        }

        // انتقال عکس تبدیل شده به بوم نقاشی
        const btnSendPhotoToEditor = document.getElementById('btn-send-photo-to-editor');
        if (btnSendPhotoToEditor) {
            btnSendPhotoToEditor.addEventListener('click', () => {
                this.sendPhotoToPixelEditor();
            });
        }

        // دکمه ریست بافت بلاک فعلی به بافت پیش‌فرض
        const btnResetTexture = document.getElementById('btn-reset-block-texture');
        if (btnResetTexture) {
            btnResetTexture.addEventListener('click', () => {
                this.resetCurrentBlockTexture();
            });
        }
    }

    renderPalettes() {
        const container = document.getElementById('palette-swatches-grid');
        if (!container || !this.pixelEditor) return;
        container.innerHTML = '';

        this.pixelEditor.palettes.minecraft.forEach(hex => {
            const sw = document.createElement('div');
            sw.className = 'color-swatch';
            sw.style.backgroundColor = hex;
            sw.title = hex;
            sw.addEventListener('click', () => this.pixelEditor.setColor(hex));
            container.appendChild(sw);
        });

        this.pixelEditor.renderRecentColors();
    }

    refreshStudioView() {
        this.renderFaceSelector();
        this.syncBlockTexturesToViewer();
        this.loadActiveTextureIntoPixelEditor();
    }

    loadActiveTextureIntoPixelEditor() {
        const key = this.getActiveTextureKey();
        const textureUrl = this.textures[key];
        if (textureUrl && this.pixelEditor) {
            this.pixelEditor.loadFromDataURL(textureUrl);
        }
    }

    handlePixelEditorUpdate(dataURL) {
        if (!this.activeBlock) return;

        const targetKey = this.getActiveTextureKey();
        this.textures[targetKey] = dataURL;
        this.modifiedKeys.add(targetKey);

        // اگر activeFace روی all باشد، تمام وجوه بلاک به‌روزرسانی شوند
        if (this.activeFace === 'all') {
            Object.values(this.activeBlock.faces).forEach(k => {
                this.textures[k] = dataURL;
                this.modifiedKeys.add(k);
            });
        }

        this.syncBlockTexturesToViewer();
        this.updateStats();
        this.saveToLocalStorage();
    }

    applyConvertedPhotoToBlock() {
        if (!this.imageConverter || !this.imageConverter.originalImage) {
            alert('لطفاً ابتدا یک عکس انتخاب یا آپلود کنید!');
            return;
        }

        const dataURL = this.imageConverter.getDataURL();
        if (!dataURL) return;

        const targetKey = this.getActiveTextureKey();
        this.textures[targetKey] = dataURL;
        this.modifiedKeys.add(targetKey);

        if (this.activeFace === 'all') {
            Object.values(this.activeBlock.faces).forEach(k => {
                this.textures[k] = dataURL;
                this.modifiedKeys.add(k);
            });
        }

        // بارگذاری روی بوم نقاشی و ویوور ۳ بعدی
        if (this.pixelEditor) {
            this.pixelEditor.loadFromDataURL(dataURL);
        }

        this.syncBlockTexturesToViewer();
        this.updateStats();
        this.saveToLocalStorage();

        // پیام موفقیت
        this.showToast(`عکس با موفقیت روی «${this.activeBlock.faName}» اعمال شد! 🎯`);
    }

    sendPhotoToPixelEditor() {
        if (!this.imageConverter || !this.imageConverter.originalImage) {
            alert('لطفاً ابتدا یک عکس انتخاب یا آپلود کنید!');
            return;
        }

        const dataURL = this.imageConverter.getDataURL();
        if (this.pixelEditor) {
            this.pixelEditor.loadFromDataURL(dataURL);
            // تغییر تب به طراحی پیکسلی
            document.querySelectorAll('.studio-tab-btn').forEach(b => {
                b.classList.toggle('active', b.dataset.tab === 'draw');
            });
            document.querySelectorAll('.studio-tab-content').forEach(c => {
                c.classList.toggle('active', c.dataset.tab === 'draw');
            });
            this.showToast('عکس برای ویرایش به بوم نقاشی منتقل شد! 🎨');
        }
    }

    syncBlockTexturesToViewer() {
        if (!this.activeBlock || !this.blockViewer) return;

        const f = this.activeBlock.faces;
        const texturesObj = {
            top: this.textures[f.top || f.all],
            bottom: this.textures[f.bottom || f.all],
            side: this.textures[f.side || f.all],
            front: this.textures[f.front || f.side || f.all]
        };

        this.blockViewer.updateTextures(texturesObj);
    }

    resetCurrentBlockTexture() {
        if (!this.activeBlock) return;
        if (!confirm(`آیا می‌خواهید بافت‌های «${this.activeBlock.faName}» به حالت اصلی برگردد؟`)) return;

        Object.values(this.activeBlock.faces).forEach(key => {
            const canvas = window.TextureGenerator.generate(key, 16);
            this.textures[key] = canvas.toDataURL('image/png');
            this.modifiedKeys.delete(key);
        });

        this.syncBlockTexturesToViewer();
        this.loadActiveTextureIntoPixelEditor();
        this.updateStats();
        this.saveToLocalStorage();
        this.showToast('بافت به حالت اولیه بازگردانی شد.');
    }

    // ==========================================
    // ۵. مرحله ۴: پیش‌نمایش و خروجی ZIP
    // ==========================================
    setupExportSection() {
        const btnExport = document.getElementById('btn-export-pack-zip');
        if (btnExport) {
            btnExport.addEventListener('click', () => {
                this.exportPackZip();
            });
        }

        const btnCopyPath = document.getElementById('btn-copy-resource-path');
        if (btnCopyPath) {
            btnCopyPath.addEventListener('click', () => {
                const path = '%appdata%\\.minecraft\\resourcepacks';
                navigator.clipboard.writeText(path).then(() => {
                    this.showToast('مسیر پوشه ماینکرفت کپی شد! ✅');
                }).catch(() => {
                    alert(path);
                });
            });
        }
    }

    refreshExportSummary() {
        const summaryName = document.getElementById('summary-pack-name');
        const summaryDesc = document.getElementById('summary-pack-desc');
        const summaryVer = document.getElementById('summary-pack-version');
        const summaryCount = document.getElementById('summary-textures-count');
        const summaryLogo = document.getElementById('summary-pack-logo');
        const listContainer = document.getElementById('summary-modified-list');

        if (summaryName) summaryName.textContent = this.packInfo.name;
        if (summaryDesc) summaryDesc.textContent = this.packInfo.description;
        if (summaryVer) summaryVer.textContent = `${this.packInfo.versionLabel} (Format ${this.packInfo.format})`;
        if (summaryCount) summaryCount.textContent = `${this.modifiedKeys.size} بافت سفارشی`;
        if (summaryLogo) summaryLogo.src = this.packInfo.logoDataURL;

        if (listContainer) {
            listContainer.innerHTML = '';
            if (this.modifiedKeys.size === 0) {
                listContainer.innerHTML = `<div class="empty-list-notice">شما هنوز هیچ بافتی را تغییر نداده‌اید، اما تمام بافت‌های دیفالت در بسته خروجی قرار خواهند گرفت!</div>`;
            } else {
                this.modifiedKeys.forEach(key => {
                    const item = document.createElement('div');
                    item.className = 'summary-texture-item';
                    item.innerHTML = `
                        <img src="${this.textures[key]}" alt="${key}" class="pixelated-img" />
                        <span class="texture-item-name">${key}.png</span>
                    `;
                    listContainer.appendChild(item);
                });
            }
        }
    }

    async exportPackZip() {
        const btnExport = document.getElementById('btn-export-pack-zip');
        const progressBox = document.getElementById('export-progress-box');
        const progressBar = document.getElementById('export-progress-bar');
        const progressText = document.getElementById('export-progress-text');

        if (btnExport) btnExport.disabled = true;
        if (progressBox) progressBox.classList.remove('hidden');

        try {
            // تصمیم برای اینکه کدام بافت‌ها صادر شوند:
            // اگر بافت‌های سفارشی داریم فقط آنها، یا تمام بافت‌های موجود در حافظه
            const texturesToExport = {};
            
            // تمام بافت‌های تغییر یافته را حتماً خروجی می‌دهیم
            this.modifiedKeys.forEach(k => {
                texturesToExport[k] = this.textures[k];
            });

            // اگر هیچ بافتی تغییر نکرده باشد، تمام بافت‌های پیش‌فرض را اضافه می‌کنیم
            if (this.modifiedKeys.size === 0) {
                Object.assign(texturesToExport, this.textures);
            }

            const result = await window.PackExporter.exportPack(
                this.packInfo,
                texturesToExport,
                (percent, statusText) => {
                    if (progressBar) progressBar.style.width = `${percent}%`;
                    if (progressText) progressText.textContent = statusText;
                }
            );

            this.showToast(`ریدرس‌پک با موفقیت صادر شد: ${result.filename} (${result.size}) 🎉`);

        } catch (err) {
            console.error(err);
            alert('خطا در تولید فایل فشرده ریدورس‌پک: ' + err.message);
        } finally {
            if (btnExport) btnExport.disabled = false;
            setTimeout(() => {
                if (progressBox) progressBox.classList.add('hidden');
            }, 3000);
        }
    }

    // ==========================================
    // ۶. ابزارهای کمکی، ذخیره‌سازی و بافت‌های پیش‌فرض
    // ==========================================
    generateDefaultTextures() {
        if (!window.DEFAULT_BLOCKS || !window.TextureGenerator) return;

        window.DEFAULT_BLOCKS.forEach(block => {
            Object.values(block.faces).forEach(key => {
                if (!this.textures[key]) {
                    const canvas = window.TextureGenerator.generate(key, 16);
                    this.textures[key] = canvas.toDataURL('image/png');
                }
            });
        });
    }

    updateStats() {
        const badge = document.getElementById('total-modified-badge');
        if (badge) {
            badge.textContent = `${this.modifiedKeys.size} تغییر یافته`;
            badge.classList.toggle('has-changes', this.modifiedKeys.size > 0);
        }
    }

    showToast(message) {
        let toast = document.getElementById('app-toast');
        if (!toast) {
            toast = document.createElement('div');
            toast.id = 'app-toast';
            toast.className = 'app-toast';
            document.body.appendChild(toast);
        }
        toast.textContent = message;
        toast.classList.add('show');
        setTimeout(() => {
            toast.classList.remove('show');
        }, 3200);
    }

    saveToLocalStorage() {
        try {
            const data = {
                packInfo: this.packInfo,
                modifiedKeys: Array.from(this.modifiedKeys),
                customTextures: {}
            };
            this.modifiedKeys.forEach(k => {
                data.customTextures[k] = this.textures[k];
            });
            localStorage.setItem('minecraft_pack_builder_state', JSON.stringify(data));
        } catch (e) {
            // ممکن است به دلیل محدودیت حجم LocalStorage رد شود
        }
    }

    loadFromLocalStorage() {
        try {
            const raw = localStorage.getItem('minecraft_pack_builder_state');
            if (!raw) return;
            const data = JSON.parse(raw);
            if (data.packInfo) {
                this.packInfo = Object.assign(this.packInfo, data.packInfo);
                const nameInput = document.getElementById('input-pack-name');
                const descInput = document.getElementById('input-pack-desc');
                if (nameInput) nameInput.value = this.packInfo.name;
                if (descInput) descInput.value = this.packInfo.description;
                if (this.packInfo.logoDataURL) this.setPackLogo(this.packInfo.logoDataURL);
            }
            if (data.modifiedKeys && data.customTextures) {
                data.modifiedKeys.forEach(k => {
                    this.modifiedKeys.add(k);
                    this.textures[k] = data.customTextures[k];
                });
            }
        } catch (e) {
            console.warn('عدم امکان بازیابی از LocalStorage:', e);
        }
    }
}

// راه‌اندازی پس از بارگذاری صفحه
window.addEventListener('DOMContentLoaded', () => {
    window.app = new MinecraftPackApp();
});
