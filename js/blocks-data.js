/**
 * پایگاه داده بلاک‌های ماینکرفت و بافت‌های پیش‌فرض
 * Minecraft Blocks Database & Procedural Default Textures
 */

const MC_VERSIONS = [
    { label: 'Minecraft 1.21 - 1.21.x (جدیدترین)', format: 34, version: '1.21' },
    { label: 'Minecraft 1.20.5 - 1.20.6', format: 32, version: '1.20.5' },
    { label: 'Minecraft 1.20.3 - 1.20.4', format: 22, version: '1.20.3' },
    { label: 'Minecraft 1.20 - 1.20.2 (Trails & Tales)', format: 15, version: '1.20' },
    { label: 'Minecraft 1.19.4', format: 13, version: '1.19.4' },
    { label: 'Minecraft 1.19.3', format: 12, version: '1.19.3' },
    { label: 'Minecraft 1.19 - 1.19.2 (The Wild Update)', format: 9, version: '1.19' },
    { label: 'Minecraft 1.18 - 1.18.2 (Caves & Cliffs II)', format: 8, version: '1.18' },
    { label: 'Minecraft 1.17 - 1.17.1 (Caves & Cliffs I)', format: 7, version: '1.17' },
    { label: 'Minecraft 1.16.2 - 1.16.5 (Nether Update)', format: 6, version: '1.16.2' },
    { label: 'Minecraft 1.15 - 1.16.1', format: 5, version: '1.15' },
    { label: 'Minecraft 1.13 - 1.14.4 (Village & Pillage)', format: 4, version: '1.14' },
    { label: 'Minecraft 1.9 - 1.12.2 (Combat / Color)', format: 3, version: '1.12' },
    { label: 'Minecraft 1.6.1 - 1.8.9 (کلاسیک و قدیمی)', format: 1, version: '1.8' }
];

const DEFAULT_BLOCKS = [
    {
        id: 'grass_block',
        name: 'Grass Block',
        faName: 'بلاک چمن',
        category: 'natural',
        icon: '🌱',
        faces: {
            top: 'grass_block_top',
            bottom: 'dirt',
            side: 'grass_block_side'
        },
        description: 'بلاک چمن طبیعی با بافت بالای سبز و کناره‌های خاکی'
    },
    {
        id: 'dirt',
        name: 'Dirt',
        faName: 'خاک (Dirt)',
        category: 'natural',
        icon: '🟫',
        faces: {
            all: 'dirt'
        },
        description: 'خاک معمولی دنیای ماینکرفت'
    },
    {
        id: 'stone',
        name: 'Stone',
        faName: 'سنگ (Stone)',
        category: 'natural',
        icon: '🪨',
        faces: {
            all: 'stone'
        },
        description: 'سنگ طبیعی زیرزمینی'
    },
    {
        id: 'cobblestone',
        name: 'Cobblestone',
        faName: 'قلوه سنگ (Cobblestone)',
        category: 'natural',
        icon: '🧱',
        faces: {
            all: 'cobblestone'
        },
        description: 'سنگ شکسته شده با طرح بافت‌دار'
    },
    {
        id: 'deepslate',
        name: 'Deepslate',
        faName: 'دیپ‌اسلیت (Deepslate)',
        category: 'natural',
        icon: '⬛',
        faces: {
            top: 'deepslate_top',
            bottom: 'deepslate_top',
            side: 'deepslate'
        },
        description: 'سنگ سخت اعماق زمین'
    },
    {
        id: 'sand',
        name: 'Sand',
        faName: 'شن و ماسه (Sand)',
        category: 'natural',
        icon: '🏖️',
        faces: {
            all: 'sand'
        },
        description: 'شن کویر و سواحل'
    },
    {
        id: 'bedrock',
        name: 'Bedrock',
        faName: 'سنگ بستر (Bedrock)',
        category: 'natural',
        icon: '🖤',
        faces: {
            all: 'bedrock'
        },
        description: 'بلاک نشکن انتهای جهان'
    },
    {
        id: 'oak_planks',
        name: 'Oak Planks',
        faName: 'تخته چوب بلوط (Oak Planks)',
        category: 'wood',
        icon: '🪵',
        faces: {
            all: 'oak_planks'
        },
        description: 'تخته چوبی استاندارد برای ساخت خانه'
    },
    {
        id: 'oak_log',
        name: 'Oak Log',
        faName: 'تنه درخت بلوط (Oak Log)',
        category: 'wood',
        icon: '🌲',
        faces: {
            top: 'oak_log_top',
            bottom: 'oak_log_top',
            side: 'oak_log'
        },
        description: 'کنده چوب طبیعی با پوست و مقطع دایره‌ای'
    },
    {
        id: 'bricks',
        name: 'Bricks',
        faName: 'آجر سرخ (Bricks)',
        category: 'wood',
        icon: '🧱',
        faces: {
            all: 'bricks'
        },
        description: 'آجر ساختمانی سرخ کلاسیک'
    },
    {
        id: 'glass',
        name: 'Glass',
        faName: 'شیشه (Glass)',
        category: 'wood',
        icon: '🪟',
        faces: {
            all: 'glass'
        },
        description: 'شیشه شفاف ساختمانی'
    },
    {
        id: 'bookshelf',
        name: 'Bookshelf',
        faName: 'قفسه کتاب (Bookshelf)',
        category: 'wood',
        icon: '📚',
        faces: {
            top: 'oak_planks',
            bottom: 'oak_planks',
            side: 'bookshelf'
        },
        description: 'کتابخانه برای اینچنت و دکور'
    },
    {
        id: 'diamond_block',
        name: 'Diamond Block',
        faName: 'بلاک الماس (Diamond Block)',
        category: 'ores',
        icon: '💎',
        faces: {
            all: 'diamond_block'
        },
        description: 'بلاک گران‌بها و درخشان فیروزه‌ای'
    },
    {
        id: 'gold_block',
        name: 'Gold Block',
        faName: 'بلاک طلا (Gold Block)',
        category: 'ores',
        icon: '🪙',
        faces: {
            all: 'gold_block'
        },
        description: 'بلاک طلای خالص زرد درخشان'
    },
    {
        id: 'iron_block',
        name: 'Iron Block',
        faName: 'بلاک آهن (Iron Block)',
        category: 'ores',
        icon: '🪙',
        faces: {
            all: 'iron_block'
        },
        description: 'بلاک فلزی آهن محکم'
    },
    {
        id: 'emerald_block',
        name: 'Emerald Block',
        faName: 'بلاک زمرد (Emerald Block)',
        category: 'ores',
        icon: '💚',
        faces: {
            all: 'emerald_block'
        },
        description: 'بلاک سبز زمردی روستاییان'
    },
    {
        id: 'obsidian',
        name: 'Obsidian',
        faName: 'آبسیدین (Obsidian)',
        category: 'ores',
        icon: '🔮',
        faces: {
            all: 'obsidian'
        },
        description: 'سنگ آذرین بنفش تیره برای پورتال ندر'
    },
    {
        id: 'tnt',
        name: 'TNT',
        faName: 'تی‌ان‌تی (TNT)',
        category: 'utility',
        icon: '🧨',
        faces: {
            top: 'tnt_top',
            bottom: 'tnt_bottom',
            side: 'tnt_side'
        },
        description: 'بلاک انفجاری با برچسب TNT'
    },
    {
        id: 'crafting_table',
        name: 'Crafting Table',
        faName: 'میز کار (Crafting Table)',
        category: 'utility',
        icon: '🔨',
        faces: {
            top: 'crafting_table_top',
            bottom: 'oak_planks',
            side: 'crafting_table_side',
            front: 'crafting_table_front'
        },
        description: 'میز ساخت ابزار و وسایل با ابزار روی بدنه'
    },
    {
        id: 'furnace',
        name: 'Furnace',
        faName: 'کوره (Furnace)',
        category: 'utility',
        icon: '🔥',
        faces: {
            top: 'furnace_top',
            bottom: 'furnace_top',
            side: 'furnace_side',
            front: 'furnace_front'
        },
        description: 'کوره ذوب سنگ و پخت غذا'
    },
    {
        id: 'netherrack',
        name: 'Netherrack',
        faName: 'ندرک (Netherrack)',
        category: 'nether_end',
        icon: '🌋',
        faces: {
            all: 'netherrack'
        },
        description: 'سنگ قرمز متخلخل جهنم ماینکرفت'
    },
    {
        id: 'glowstone',
        name: 'Glowstone',
        faName: 'گلوستون (Glowstone)',
        category: 'nether_end',
        icon: '💡',
        faces: {
            all: 'glowstone'
        },
        description: 'سنگ درخشان زرد ندر با کریستال‌های نورانی'
    },
    {
        id: 'end_stone',
        name: 'End Stone',
        faName: 'سنگ اِند (End Stone)',
        category: 'nether_end',
        icon: '🪐',
        faces: {
            all: 'end_stone'
        },
        description: 'سنگ زرد کم‌رنگ جزیره اژدهای اندر'
    }
];

// تولیدکننده‌های رویه‌ای (Procedural) برای بافت‌های پیش‌فرض 16x16 ماینکرفت
class TextureGenerator {
    static createEmptyCanvas(size = 16) {
        const canvas = document.createElement('canvas');
        canvas.width = size;
        canvas.height = size;
        const ctx = canvas.getContext('2d');
        ctx.imageSmoothingEnabled = false;
        return { canvas, ctx };
    }

    static noiseColor(baseR, baseG, baseB, variance, alpha = 255) {
        const v = (Math.random() - 0.5) * variance;
        const r = Math.min(255, Math.max(0, Math.round(baseR + v)));
        const g = Math.min(255, Math.max(0, Math.round(baseG + v)));
        const b = Math.min(255, Math.max(0, Math.round(baseB + v)));
        return `rgba(${r},${g},${b},${alpha / 255})`;
    }

    static generate(textureKey, size = 16) {
        const { canvas, ctx } = this.createEmptyCanvas(size);

        switch (textureKey) {
            case 'dirt':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(134, 96, 67, 36);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'grass_block_top':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(85, 155, 45, 40);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'grass_block_side':
                // پس‌زمینه خاک
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(134, 96, 67, 36);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                // لایه رویی چمن آویزان
                for (let x = 0; x < size; x++) {
                    const hang = 2 + (x % 3 === 0 ? 2 : (x % 2 === 0 ? 1 : 0));
                    for (let y = 0; y < hang; y++) {
                        ctx.fillStyle = this.noiseColor(85, 155, 45, 30);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'stone':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(120, 120, 120, 30);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'cobblestone':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        const isBorder = (x % 4 === 0 || y % 4 === 0);
                        ctx.fillStyle = isBorder ? this.noiseColor(80, 80, 80, 20) : this.noiseColor(130, 130, 130, 45);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'deepslate':
            case 'deepslate_top':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        const v = (y % 4 < 2) ? 15 : 0;
                        ctx.fillStyle = this.noiseColor(50 + v, 52 + v, 56 + v, 20);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'sand':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(219, 207, 163, 24);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'bedrock':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(40, 40, 40, 60);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'oak_planks':
                for (let y = 0; y < size; y++) {
                    const isLine = (y % 4 === 0);
                    for (let x = 0; x < size; x++) {
                        if (isLine) {
                            ctx.fillStyle = '#6d4c26';
                        } else {
                            ctx.fillStyle = this.noiseColor(162, 130, 78, 20);
                        }
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'oak_log':
                for (let x = 0; x < size; x++) {
                    const isGroove = (x % 4 === 0);
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = isGroove ? '#483822' : this.noiseColor(106, 84, 53, 25);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'oak_log_top':
                ctx.fillStyle = '#b7975b';
                ctx.fillRect(0, 0, size, size);
                // حلقه‌های سالیانه درخت
                ctx.strokeStyle = '#8d703b';
                ctx.lineWidth = 1;
                ctx.strokeRect(3, 3, 10, 10);
                ctx.strokeRect(5, 5, 6, 6);
                // پوست دور
                ctx.strokeStyle = '#483822';
                ctx.strokeRect(0, 0, 16, 16);
                break;

            case 'bricks':
                ctx.fillStyle = '#b0b0b0'; // ملات خاکستری
                ctx.fillRect(0, 0, size, size);
                // ردیف‌های آجر
                for (let r = 0; r < 4; r++) {
                    const y = r * 4;
                    const shift = (r % 2 === 0) ? 0 : 4;
                    for (let b = -4; b < size + 4; b += 8) {
                        ctx.fillStyle = this.noiseColor(150, 60, 45, 20);
                        ctx.fillRect(b + shift + 1, y + 1, 7, 3);
                    }
                }
                break;

            case 'glass':
                ctx.clearRect(0, 0, size, size);
                ctx.fillStyle = 'rgba(255, 255, 255, 0.15)';
                ctx.fillRect(0, 0, size, size);
                // کادر شیشه
                ctx.fillStyle = '#c5d8dc';
                ctx.fillRect(0, 0, 16, 1);
                ctx.fillRect(0, 15, 16, 1);
                ctx.fillRect(0, 0, 1, 16);
                ctx.fillRect(15, 0, 1, 16);
                // رگه‌های بازتاب نور
                ctx.fillStyle = '#ffffff';
                ctx.fillRect(3, 3, 2, 2);
                ctx.fillRect(5, 5, 2, 2);
                ctx.fillRect(10, 10, 2, 2);
                break;

            case 'bookshelf':
                // تخته چوب پایه
                for (let y = 0; y < size; y++) {
                    for (let x = 0; x < size; x++) {
                        ctx.fillStyle = (y % 8 === 0) ? '#6d4c26' : this.noiseColor(150, 115, 68, 15);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                // کتاب‌ها در دو طبقه
                const colors = ['#8c2222', '#1f5927', '#224d82', '#9c7b28', '#5b2b73'];
                for (let row = 0; row < 2; row++) {
                    const startY = row * 8 + 1;
                    let curX = 1;
                    while (curX < 15) {
                        const bookW = Math.floor(Math.random() * 2) + 1;
                        ctx.fillStyle = colors[Math.floor(Math.random() * colors.length)];
                        ctx.fillRect(curX, startY, bookW, 6);
                        curX += bookW;
                    }
                }
                break;

            case 'diamond_block':
                ctx.fillStyle = '#42c0c7';
                ctx.fillRect(0, 0, size, size);
                ctx.strokeStyle = '#28888f';
                ctx.strokeRect(0, 0, 16, 16);
                ctx.strokeRect(3, 3, 10, 10);
                for (let x = 1; x < 15; x++) {
                    for (let y = 1; y < 15; y++) {
                        if ((x + y) % 3 === 0) {
                            ctx.fillStyle = '#6de8f0';
                            ctx.fillRect(x, y, 1, 1);
                        }
                    }
                }
                break;

            case 'gold_block':
                ctx.fillStyle = '#e5b92b';
                ctx.fillRect(0, 0, size, size);
                ctx.strokeStyle = '#a47e14';
                ctx.strokeRect(0, 0, 16, 16);
                ctx.strokeRect(3, 3, 10, 10);
                for (let x = 1; x < 15; x++) {
                    for (let y = 1; y < 15; y++) {
                        if ((x + y) % 2 === 0) {
                            ctx.fillStyle = '#fce462';
                            ctx.fillRect(x, y, 1, 1);
                        }
                    }
                }
                break;

            case 'iron_block':
                ctx.fillStyle = '#dcdcdc';
                ctx.fillRect(0, 0, size, size);
                ctx.strokeStyle = '#a0a0a0';
                ctx.strokeRect(0, 0, 16, 16);
                ctx.strokeRect(2, 2, 12, 12);
                break;

            case 'emerald_block':
                ctx.fillStyle = '#179844';
                ctx.fillRect(0, 0, size, size);
                ctx.strokeStyle = '#0e5f2a';
                ctx.strokeRect(0, 0, 16, 16);
                ctx.strokeRect(3, 3, 10, 10);
                ctx.fillStyle = '#3ce076';
                ctx.fillRect(4, 4, 3, 3);
                break;

            case 'obsidian':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        const rand = Math.random();
                        if (rand < 0.15) ctx.fillStyle = '#3c2759'; // بنفش بلورین
                        else if (rand < 0.5) ctx.fillStyle = '#1c1527';
                        else ctx.fillStyle = '#100c17';
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'tnt_top':
            case 'tnt_bottom':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(180, 50, 40, 30);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                ctx.fillStyle = '#404040';
                ctx.fillRect(7, 7, 2, 2); // فیتیله
                break;

            case 'tnt_side':
                // بدنه قرمز
                ctx.fillStyle = '#bd3324';
                ctx.fillRect(0, 0, 16, 16);
                // نوار سفید وسط
                ctx.fillStyle = '#e8e8e8';
                ctx.fillRect(0, 5, 16, 6);
                // نوشته TNT سیاه
                ctx.fillStyle = '#1c1c1c';
                // T
                ctx.fillRect(2, 6, 3, 1);
                ctx.fillRect(3, 7, 1, 3);
                // N
                ctx.fillRect(6, 6, 1, 4);
                ctx.fillRect(7, 7, 1, 1);
                ctx.fillRect(8, 8, 1, 1);
                ctx.fillRect(9, 6, 1, 4);
                // T
                ctx.fillRect(11, 6, 3, 1);
                ctx.fillRect(12, 7, 1, 3);
                break;

            case 'crafting_table_top':
                // صفحه چوبی با شبکه ۴ تایی
                ctx.fillStyle = '#ab834a';
                ctx.fillRect(0, 0, 16, 16);
                ctx.strokeStyle = '#5f4422';
                ctx.strokeRect(2, 2, 12, 12);
                ctx.strokeRect(2, 8, 12, 1);
                ctx.strokeRect(8, 2, 1, 12);
                break;

            case 'crafting_table_side':
            case 'crafting_table_front':
                // چوب با اره و چکش
                ctx.fillStyle = '#ab834a';
                ctx.fillRect(0, 0, 16, 16);
                ctx.fillStyle = '#42311c';
                ctx.fillRect(0, 12, 16, 4);
                // ابزار ساده
                ctx.fillStyle = '#6f7478';
                ctx.fillRect(4, 4, 2, 6);
                ctx.fillRect(10, 4, 2, 6);
                break;

            case 'furnace_top':
            case 'furnace_side':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(100, 100, 100, 25);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'furnace_front':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(100, 100, 100, 25);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                // دهانه کوره
                ctx.fillStyle = '#222222';
                ctx.fillRect(3, 7, 10, 6);
                ctx.fillStyle = '#e66514'; // شعله کم‌رنگ
                ctx.fillRect(5, 10, 6, 2);
                break;

            case 'netherrack':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(112, 38, 38, 40);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'glowstone':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(176, 140, 68, 50);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            case 'end_stone':
                for (let x = 0; x < size; x++) {
                    for (let y = 0; y < size; y++) {
                        ctx.fillStyle = this.noiseColor(220, 224, 160, 30);
                        ctx.fillRect(x, y, 1, 1);
                    }
                }
                break;

            default:
                // بافت دیفالت شطرنجی بنفش/مشکی مفقود ماینکرفت (Missing Texture)
                ctx.fillStyle = '#000000';
                ctx.fillRect(0, 0, 16, 16);
                ctx.fillStyle = '#f800f8';
                ctx.fillRect(0, 0, 8, 8);
                ctx.fillRect(8, 8, 8, 8);
                break;
        }

        return canvas;
    }

    /**
     * تولید لوگوی پیش‌فرض ریورس‌پک
     */
    static generatePackLogo(title = 'Pack', size = 64) {
        const { canvas, ctx } = this.createEmptyCanvas(size);
        // پس‌زمینه گرادیانتی شیک تیره
        const grad = ctx.createLinearGradient(0, 0, size, size);
        grad.addColorStop(0, '#1e293b');
        grad.addColorStop(1, '#0f172a');
        ctx.fillStyle = grad;
        ctx.fillRect(0, 0, size, size);

        // حاشیه الماسی
        ctx.strokeStyle = '#06b6d4';
        ctx.lineWidth = 2;
        ctx.strokeRect(2, 2, size - 4, size - 4);

        // آیکون مکعب ماینکرفت کوچک در مرکز
        const mid = size / 2;
        ctx.fillStyle = '#10b981';
        ctx.fillRect(mid - 12, mid - 12, 24, 8); // بالای چمن
        ctx.fillStyle = '#866043';
        ctx.fillRect(mid - 12, mid - 4, 24, 16); // خاک

        return canvas.toDataURL('image/png');
    }
}

// ذخیره در فضای سراسری
window.MC_VERSIONS = MC_VERSIONS;
window.DEFAULT_BLOCKS = DEFAULT_BLOCKS;
window.TextureGenerator = TextureGenerator;
