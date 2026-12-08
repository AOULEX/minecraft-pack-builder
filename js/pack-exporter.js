/**
 * صادرکننده رسمی ریدورس‌پک ماینکرفت به صورت فایل فشرده ZIP استاندارد
 * Minecraft Resource Pack Exporter Engine
 */

class PackExporter {
    constructor() {
        this.zip = null;
    }

    /**
     * تبدیل DataURL تصویر PNG به باینری Uint8Array برای افزودن به ZIP
     */
    static dataURLtoUint8Array(dataURL) {
        const base64 = dataURL.split(',')[1];
        const binaryString = window.atob(base64);
        const len = binaryString.length;
        const bytes = new Uint8Array(len);
        for (let i = 0; i < len; i++) {
            bytes[i] = binaryString.charCodeAt(i);
        }
        return bytes;
    }

    /**
     * ساخت ساختار pack.mcmeta استاندارد ماینکرفت
     */
    static generateMcmeta(format, description) {
        const mcmetaObj = {
            pack: {
                pack_format: parseInt(format, 10) || 34,
                description: description || 'ساخته شده با ماینکرفت پک میکر - Minecraft Resource Pack'
            }
        };
        return JSON.stringify(mcmetaObj, null, 2);
    }

    /**
     * ایجاد پکیج زیپ نهایی و دانلود آن
     */
    static async exportPack(packInfo, texturesMap, onProgress = null) {
        if (typeof JSZip === 'undefined') {
            throw new Error('کتابخانه JSZip یافت نشد.');
        }

        const zip = new JSZip();

        if (onProgress) onProgress(10, 'در حال تولید ساختار فایل‌های ماینکرفت...');

        // ۱. ساخت pack.mcmeta
        const mcmetaContent = this.generateMcmeta(packInfo.format, packInfo.description);
        zip.file('pack.mcmeta', mcmetaContent);

        // ۲. اضافه کردن لوگوی پک (pack.png)
        if (packInfo.logoDataURL) {
            const logoBytes = this.dataURLtoUint8Array(packInfo.logoDataURL);
            zip.file('pack.png', logoBytes);
        }

        // ۳. ساخت پوشه‌های استاندارد ماینکرفت
        // assets/minecraft/textures/block/
        const blockFolder = zip.folder('assets').folder('minecraft').folder('textures').folder('block');

        if (onProgress) onProgress(30, 'در حال پردازش و افزودن بافت‌های بلاک‌ها...');

        const textureKeys = Object.keys(texturesMap);
        let count = 0;

        for (const key of textureKeys) {
            const dataUrl = texturesMap[key];
            if (dataUrl) {
                const bytes = this.dataURLtoUint8Array(dataUrl);
                blockFolder.file(`${key}.png`, bytes);
                count++;
            }
        }

        // افزودن یک فایل README کوچک داخل پک برای راحتی کاربر
        const readmeContent = `===========================================
پک ریسورس ماینکرفت: ${packInfo.name}
توضیحات: ${packInfo.description}
نسخه هدف: ${packInfo.versionLabel || 'Minecraft 1.21+'}
تعداد بافت‌های سفارشی: ${count}
سازنده: Minecraft Pack Creator Studio
===========================================
نحوه نصب:
۱. کلیدهای Win + R را فشار دهید و تایپ کنید: %appdata%\\.minecraft\\resourcepacks
۲. این فایل فشرده (ZIP) را همانجا قرار دهید.
۳. بازی ماینکرفت را اجرا کرده، به منوی Options > Resource Packs بروید و آن را فعال کنید!
`;
        zip.file('README_FA.txt', readmeContent);

        if (onProgress) onProgress(70, 'در حال فشرده‌سازی فایل نهایی ZIP...');

        // تولید باینری فایل فشرده
        const zipBlob = await zip.generateAsync({
            type: 'blob',
            compression: 'DEFLATE',
            compressionOptions: { level: 6 }
        }, (metadata) => {
            if (onProgress) {
                const percent = Math.round(70 + (metadata.percent * 0.28));
                onProgress(percent, `در حال فشرده‌سازی (${Math.round(metadata.percent)}%)...`);
            }
        });

        if (onProgress) onProgress(100, 'آماده دانلود!');

        // ایجاد لینک دانلود در مرورگر
        const cleanName = (packInfo.name || 'Minecraft_Custom_Pack')
            .trim()
            .replace(/[\\/:*?"<>|]/g, '_')
            .replace(/\s+/g, '_');
        const filename = `${cleanName}.zip`;

        this.triggerDownload(zipBlob, filename);

        return {
            filename,
            size: (zipBlob.size / 1024).toFixed(1) + ' KB',
            textureCount: count
        };
    }

    /**
     * فعال‌سازی دانلود خودکار در مرورگر
     */
    static triggerDownload(blob, filename) {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = filename;
        document.body.appendChild(a);
        a.click();
        setTimeout(() => {
            document.body.removeChild(a);
            URL.revokeObjectURL(url);
        }, 1500);
    }
}

window.PackExporter = PackExporter;
