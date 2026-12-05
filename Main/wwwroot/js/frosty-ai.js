// Frosty AI Assistant — floating concierge + AI tools on the game detail page.
(function () {
    'use strict';

    function antiforgeryToken() {
        return document.querySelector('#antiforgeryForm input[name="__RequestVerificationToken"]')?.value || '';
    }

    function notify(message, type) {
        if (!message) return;
        if (typeof window.frostyToast === 'function') {
            window.frostyToast(message, type === 'error' ? 'error' : 'success');
        }
    }

    function formatMoney(value) {
        const amount = Number(value || 0);
        return amount <= 0 ? 'Miễn phí' : amount.toLocaleString('vi-VN') + 'đ';
    }

    function getPageContext() {
        const path = window.location.pathname || '/';
        let pageType = 'Other';
        let gameId = null;

        if (/^\/Home\/Detail\//i.test(path)) {
            pageType = 'GameDetail';
            const tools = document.querySelector('[data-ai-tools]');
            const fromDom = Number(tools?.getAttribute('data-game-id') || 0);
            const meta = document.querySelector('meta[name="frosty-game-id"]');
            const fromMeta = Number(meta?.getAttribute('content') || 0);

            if (fromDom > 0) {
                gameId = fromDom;
            } else if (fromMeta > 0) {
                gameId = fromMeta;
            } else {
                const match = path.match(/\/Home\/Detail\/(\d+)/i);
                gameId = match ? Number(match[1]) : null;
            }
        } else if (/^\/Home\/Cart/i.test(path) || /^\/Cart/i.test(path)) {
            pageType = 'Cart';
        } else if (/^\/Library/i.test(path)) {
            pageType = 'Library';
        } else if (/^\/Wishlist/i.test(path)) {
            pageType = 'Wishlist';
        } else if (path === '/' || /^\/Home(\/Index)?$/i.test(path)) {
            pageType = 'Home';
        }

        return { url: path, pageType: pageType, gameId: gameId };
    }

    // WebGL chỉ trả về GPU mà TRÌNH DUYỆT dùng để render, không liệt kê mọi card trong máy.
    // Vì vậy thử nhiều ngữ cảnh + WebGPU "high-performance" rồi chọn ứng viên rời trước.
    function collectWebglGpus() {
        const found = [];
        const preferences = ['high-performance'];
        preferences.forEach(preference => {
            try {
                const canvas = document.createElement('canvas');
                const options = {
                    powerPreference: preference,
                    failIfMajorPerformanceCaveat: false,
                    antialias: false,
                    depth: false,
                    stencil: false
                };
                ['webgl2', 'webgl', 'experimental-webgl'].forEach(contextName => {
                    try {
                        const canvas = document.createElement('canvas');
                        // Mỗi canvas chỉ tạo một loại context; tạo canvas riêng ở mỗi vòng lặp.
                        const gl = canvas.getContext(contextName, options);
                        if (!gl) return;
                        const debugInfo = gl.getExtension('WEBGL_debug_renderer_info');
                        const vendor = String((debugInfo && gl.getParameter(debugInfo.UNMASKED_VENDOR_WEBGL)) || gl.getParameter(gl.VENDOR) || '');
                        const renderer = String((debugInfo && gl.getParameter(debugInfo.UNMASKED_RENDERER_WEBGL)) || gl.getParameter(gl.RENDERER) || '');
                        if (vendor || renderer) found.push({ vendor, renderer, combined: (vendor + ' ' + renderer).replace(/\s+/g, ' ').trim(), via: 'WebGL ' + contextName + ' · ' + preference });
                    } catch { /* Context này có thể bị chặn; thử context tiếp theo. */ }
                });
            } catch {
                // WebGL có thể bị chặn bởi cài đặt quyền riêng tư.
            }
        });
        return found;
    }

    async function collectWebGpuAdapter() {
        try {
            if (!navigator.gpu || typeof navigator.gpu.requestAdapter !== 'function') return null;
            const adapter = await navigator.gpu.requestAdapter({ powerPreference: 'high-performance' });
            if (!adapter) return null;
            const info = adapter.info
                || (typeof adapter.requestAdapterInfo === 'function' ? await adapter.requestAdapterInfo() : null);
            if (!info) return null;
            const combined = [info.vendor, info.architecture, info.device, info.description]
                .filter(Boolean).join(' ').replace(/\s+/g, ' ').trim();
            return combined ? { vendor: info.vendor || '', renderer: combined, combined: combined, via: 'WebGPU · high-performance' } : null;
        } catch {
            return null;
        }
    }

    function looksDiscrete(name) {
        const value = String(name || '').toLowerCase();
        return /nvidia|geforce|\brtx\b|\bgtx\b|\brx\s*\d{4}|radeon\s+rx|arc\s*[ab]\d{3}|apple\s+m\d/.test(value);
    }

    async function autoDetectSpecs() {
        const cores = Number(navigator.hardwareConcurrency || 0);
        const memory = Number(navigator.deviceMemory || 0);
        const webglGpus = collectWebglGpus();
        const webGpu = await collectWebGpuAdapter();
        const candidates = webGpu ? [webGpu].concat(webglGpus) : webglGpus;

        // Ưu tiên ứng viên card rời; nếu không có thì lấy ứng viên đầu tiên (thường là iGPU).
        const best = candidates.find(item => looksDiscrete(item.combined)) || candidates[0] || null;
        const vendor = best?.vendor || '';
        const renderer = best?.renderer || '';
        const gpu = best?.combined || '';

        return {
            cores: cores,
            ramGb: memory,
            vendor: vendor,
            renderer: renderer,
            gpu: gpu,
            via: best?.via || '',
            candidates: candidates,
            hasDiscrete: candidates.some(item => looksDiscrete(item.combined)),
            cleanGpu: cleanGpuName(renderer || gpu)
        };
    }

    function finalizeGpuName(name) {
        return String(name || '')
            .replace(/\s+(Direct3D|OpenGL|Vulkan|vs_\d+_\d+|ps_\d+_\d+).*$/i, '')
            .replace(/[,\s]+$/, '')
            .replace(/\s+/g, ' ')
            .trim();
    }

    function cleanGpuName(raw) {
        if (!raw) return '';

        let value = String(raw).replace(/\s+/g, ' ').trim();
        value = value
            .replace(/\(0x[0-9a-f]+\)/gi, ' ')
            .replace(/\bANGLE\b/gi, ' ')
            .replace(/Direct3D\d*/gi, ' ')
            .replace(/\bvs_\d+_\d+\b/gi, ' ')
            .replace(/\bps_\d+_\d+\b/gi, ' ')
            .replace(/\bD3D\d+\b/gi, ' ')
            .replace(/OpenGL Engine/gi, ' ')
            .replace(/\bOpenGL\b/gi, ' ')
            .replace(/\bPCI\s*ID\b/gi, ' ')
            .replace(/\bDirect3D11\b/gi, ' ')
            .replace(/\bvs_5_0\b|\bps_5_0\b/gi, ' ')
            .replace(/Google Inc\.?/gi, ' ');

        const nvidia = value.match(/NVIDIA\s+(?:GeForce\s+)?(?:RTX|GTX|MX)\s+\d{3,4}(?:\s+(?:Ti|Super))?/i)
            || value.match(/\b(?:RTX|GTX)\s+\d{4}(?:\s+(?:Ti|Super))?/i);
        if (nvidia) return finalizeGpuName(nvidia[0].replace(/GeForce\s+/i, ''));

        const amd = value.match(/AMD\s+Radeon\s+(?:RX\s*)?\d{4}(?:\s+(?:XTX|XT))?/i)
            || value.match(/\bRX\s+\d{4}(?:\s+(?:XTX|XT))?/i);
        if (amd) {
            const name = /^amd/i.test(amd[0]) ? amd[0] : 'AMD Radeon ' + amd[0];
            return finalizeGpuName(name);
        }

        const arc = value.match(/Intel(?:\(R\))?\s+Arc(?:\(TM\))?\s+[AB]\d{3}/i);
        if (arc) return finalizeGpuName(arc[0].replace(/\(R\)|\(TM\)/gi, ''));

        const radeonGraphics = value.match(/Radeon(?:\(TM\))?[^,]*Graphics/i);
        if (radeonGraphics) return 'AMD Radeon Graphics';

        const intel = value.match(/Intel(?:\(R\))?\s+(?:Arc|UHD|Iris|HD)\s+Graphics(?:\s+\d+)?/i);
        if (intel) {
            return finalizeGpuName(intel[0].replace(/Intel\(R\)/i, 'Intel'));
        }

        const apple = value.match(/Apple\s+M\d(?:\s+(?:Pro|Max|Ultra))?/i);
        if (apple) return apple[0];

        const fallback = value
            .split(/[,()]/)[0]
            .replace(/\b(Google|Inc\.?|ANGLE|Intel|NVIDIA|AMD|Corporation)\b/gi, '')
            .replace(/\s+/g, ' ')
            .trim();

        return fallback.slice(0, 60);
    }

    function isOnboardGpu(name) {
        const value = (name || '').toLowerCase();
        if (!value) return false;
        // Arc A/B là card rời, không phải card onboard.
        if (/\barc\s*[ab]\d{3}/.test(value)) return false;
        if (/nvidia|geforce|\brtx\b|\bgtx\b|\brx\s*\d{4}|radeon\s+rx|apple\s+m\d/.test(value)) return false;
        return value.includes('intel')
            || value.includes('uhd')
            || value.includes('iris')
            || value.includes('hd graphics')
            || value.includes('arc graphics')
            || (value.includes('radeon') && value.includes('graphics'))
            || value.includes('vega');
    }

    function matchGpuOption(renderer) {
        const value = String(renderer || '').toLowerCase().replace(/\(r\)|\(tm\)/g, '');
        let match;

        if ((match = value.match(/\brtx\s+(\d{4})/))) {
            const model = 'RTX ' + match[1];
            const isSuper = /\bsuper\b/.test(value);
            const isTi = /\bti\b/.test(value);
            if (isSuper && isTi) return model + ' Ti Super';
            if (isSuper) return model + ' Super';
            if (isTi) return model + ' Ti';
            return model;
        }
        if ((match = value.match(/\bgtx\s+(\d{4})/))) return 'GTX ' + match[1];
        if ((match = value.match(/\brx\s+(\d{4})/))) {
            const model = 'RX ' + match[1];
            if (/\bxtx\b/.test(value)) return model + ' XTX';
            if (/\bxt\b/.test(value)) return model + ' XT';
            return model;
        }
        if ((match = value.match(/\barc\s+([ab]\d{3})/))) return 'Intel Arc ' + match[1].toUpperCase();
        if (value.includes('arc')) return 'Intel Arc Graphics';
        if (value.includes('iris')) return 'Intel Iris Xe';
        if (value.includes('uhd') || value.includes('hd graphics')) return 'Intel UHD Graphics';
        if (value.includes('radeon') && value.includes('graphics')) return 'AMD Radeon Graphics';
        if ((match = value.match(/apple\s+(m\d)/))) return 'Apple ' + match[1].toUpperCase();
        return null;
    }

    function pickSelectValue(select, value, label) {
        if (!select || !value) return false;
        const text = String(value);
        let option = [...select.options].find(item => item.value === text);
        if (!option) {
            option = document.createElement('option');
            option.value = text;
            option.textContent = label || text;
            select.appendChild(option);
        }
        select.value = option.value;
        return true;
    }

    function ensureGpuOptions(select) {
        if (!select) return;
        const options = [
            ['RTX 2050', 'NVIDIA GeForce RTX 2050'],
            ['RTX 3050', 'NVIDIA GeForce RTX 3050 / 4060'],
            ['RX 6600', 'AMD Radeon RX 6600'],
            ['Intel UHD Graphics', 'Intel UHD Graphics'],
            ['Intel Iris Xe', 'Intel Iris Xe Graphics'],
            ['AMD Radeon Graphics', 'AMD Radeon Graphics (Onboard)']
        ];
        options.forEach(([value, label]) => {
            if (![...select.options].some(option => option.value === value)) {
                const option = document.createElement('option');
                option.value = value;
                option.textContent = label;
                select.appendChild(option);
            }
        });
    }

    function pickRamOption(select, ramGb) {
        if (!select) return;
        const options = [...select.options].map(item => Number(item.value)).filter(Number.isFinite);
        if (!options.length) return;
        const target = Math.max(4, Math.round(Number(ramGb) || 8));
        const nearest = options.reduce((best, current) =>
            Math.abs(current - target) < Math.abs(best - target) ? current : best, options[0]);
        select.value = String(nearest);
    }

    function createSvgIcon(name) {
        const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
        svg.setAttribute('viewBox', '0 0 24 24');
        svg.setAttribute('fill', 'none');
        svg.setAttribute('stroke', 'currentColor');
        svg.setAttribute('stroke-width', '1.8');
        svg.setAttribute('stroke-linecap', 'round');
        svg.setAttribute('stroke-linejoin', 'round');
        svg.setAttribute('aria-hidden', 'true');

        const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
        if (name === 'cart') {
            path.setAttribute('d', 'M3 3h2l2.2 10.2a2 2 0 0 0 2 1.6h7.6a2 2 0 0 0 2-1.6L20 7H6');
            const circle1 = document.createElementNS('http://www.w3.org/2000/svg', 'circle');
            circle1.setAttribute('cx', '9.5'); circle1.setAttribute('cy', '19.5'); circle1.setAttribute('r', '1.2');
            const circle2 = document.createElementNS('http://www.w3.org/2000/svg', 'circle');
            circle2.setAttribute('cx', '17.5'); circle2.setAttribute('cy', '19.5'); circle2.setAttribute('r', '1.2');
            svg.appendChild(path); svg.appendChild(circle1); svg.appendChild(circle2);
        } else {
            path.setAttribute('d', 'M7 17 17 7M9 7h8v8');
            svg.appendChild(path);
        }
        return svg;
    }

    function initWidget() {
        const root = document.getElementById('frostyAi');
        if (!root) return;

        const toggle = document.getElementById('frostyAiToggle');
        const panel = document.getElementById('frostyAiPanel');
        const closeButton = document.getElementById('frostyAiClose');
        const messages = document.getElementById('frostyAiMessages');
        const form = document.getElementById('frostyAiForm');
        const input = document.getElementById('frostyAiInput');
        const sendButton = document.getElementById('frostyAiSend');

        if (!toggle || !panel || !messages || !form || !input) return;

        let opened = false;
        let busy = false;
        let greeted = false;

        function scrollToBottom() {
            messages.scrollTop = messages.scrollHeight;
        }

        function addMessage(text, role) {
            const row = document.createElement('div');
            row.className = 'frosty-ai-msg ' + (role === 'user' ? 'is-user' : 'is-bot');

            const bubble = document.createElement('div');
            bubble.className = 'frosty-ai-bubble';
            bubble.textContent = text || '';
            row.appendChild(bubble);
            messages.appendChild(row);
            scrollToBottom();
            return bubble;
        }

        function addTyping() {
            const row = document.createElement('div');
            row.className = 'frosty-ai-msg is-bot is-typing';

            const bubble = document.createElement('div');
            bubble.className = 'frosty-ai-bubble frosty-ai-typing';
            bubble.innerHTML = '<span></span><span></span><span></span>';
            row.appendChild(bubble);
            messages.appendChild(row);
            scrollToBottom();
            return row;
        }

        function setOpen(next) {
            opened = next;
            toggle.setAttribute('aria-expanded', next ? 'true' : 'false');
            root.classList.toggle('is-open', next);

            if (next) {
                panel.hidden = false;
                requestAnimationFrame(() => panel.classList.add('is-open'));

                if (!greeted) {
                    greeted = true;
                    const hello = root.dataset.authenticated === 'true'
                        ? 'Xin chào! Mình là Frosty AI Concierge 🤖 Bạn đang tìm game gì hôm nay? Mình có thể gợi ý theo ngân sách, tóm tắt đánh giá hoặc kiểm tra cấu hình máy.'
                        : 'Xin chào! Mình là Frosty AI Concierge 🤖 Bạn có thể hỏi mình về game, cấu hình PC hoặc cách mua hàng. Đăng nhập để thêm game vào giỏ nhé!';
                    setTimeout(() => addMessage(hello, 'bot'), 180);
                }

                setTimeout(() => input.focus(), 260);
            } else {
                panel.classList.remove('is-open');
                window.setTimeout(() => {
                    if (!opened) panel.hidden = true;
                }, 220);
            }
        }

        function renderCards(bubble, games) {
            const list = Array.isArray(games) ? games : [];
            if (!list.length) return;

            const grid = document.createElement('div');
            grid.className = 'frosty-ai-cards';

            list.forEach(game => {
                const card = document.createElement('article');
                card.className = 'frosty-ai-card';

                const media = document.createElement('a');
                media.className = 'frosty-ai-card-media';
                media.href = game.url || '#';

                const image = document.createElement('img');
                image.src = game.coverUrl || '/images/games/placeholder.jpg';
                image.alt = game.title || 'Game';
                image.loading = 'lazy';
                media.appendChild(image);

                if (Number(game.discountPercent) > 0) {
                    const discount = document.createElement('span');
                    discount.className = 'frosty-ai-card-discount';
                    discount.textContent = '-' + Number(game.discountPercent) + '%';
                    media.appendChild(discount);
                }

                const body = document.createElement('div');
                body.className = 'frosty-ai-card-body';

                const title = document.createElement('a');
                title.className = 'frosty-ai-card-title';
                title.href = game.url || '#';
                title.textContent = game.title || 'Game';

                const priceRow = document.createElement('div');
                priceRow.className = 'frosty-ai-card-price-row';

                const price = document.createElement('span');
                price.className = 'frosty-ai-card-price';
                price.textContent = formatMoney(game.price);
                priceRow.appendChild(price);

                if (game.isOnSale && Number(game.originalPrice) > Number(game.price)) {
                    const oldPrice = document.createElement('span');
                    oldPrice.className = 'frosty-ai-card-old';
                    oldPrice.textContent = formatMoney(game.originalPrice);
                    priceRow.appendChild(oldPrice);
                }

                const actions = document.createElement('div');
                actions.className = 'frosty-ai-card-actions';

                const cartButton = document.createElement('button');
                cartButton.type = 'button';
                cartButton.className = 'frosty-ai-card-cart';
                cartButton.appendChild(createSvgIcon('cart'));
                const cartLabel = document.createElement('span');
                cartLabel.textContent = 'Thêm vào giỏ';
                cartButton.appendChild(cartLabel);
                cartButton.addEventListener('click', () => addToCart(game.gameId, cartButton));

                const detailLink = document.createElement('a');
                detailLink.className = 'frosty-ai-card-detail';
                detailLink.href = game.url || '#';
                detailLink.textContent = 'Chi tiết';

                actions.appendChild(cartButton);
                actions.appendChild(detailLink);

                body.appendChild(title);
                body.appendChild(priceRow);
                body.appendChild(actions);
                card.appendChild(media);
                card.appendChild(body);
                grid.appendChild(card);
            });

            bubble.appendChild(grid);
            scrollToBottom();
        }

        async function addToCart(gameId, button) {
            if (!gameId || button.disabled) return;
            button.disabled = true;

            try {
                const response = await fetch('/Cart/AddAjax', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': antiforgeryToken()
                    },
                    body: JSON.stringify({ gameId: Number(gameId) })
                });
                const data = await response.json().catch(() => ({}));

                if (!response.ok || !data.success) {
                    if (data.loginUrl) {
                        window.location.href = data.loginUrl;
                        return;
                    }
                    throw new Error(data.message || 'Không thể thêm vào giỏ hàng.');
                }

                const badge = document.getElementById('cartCount');
                if (badge && typeof data.count === 'number') {
                    badge.textContent = String(data.count);
                }
                notify(data.message || 'Đã thêm vào giỏ hàng.', 'success');
            } catch (error) {
                notify(error.message || 'Không thể thêm vào giỏ hàng.', 'error');
            } finally {
                button.disabled = false;
            }
        }

        async function submitPrompt(rawPrompt) {
            const prompt = (rawPrompt || '').trim();
            if (!prompt || busy) return;

            busy = true;
            sendButton.disabled = true;
            addMessage(prompt, 'user');
            const typing = addTyping();

            try {
                const conversationHistory = Array.from(messages.querySelectorAll('.frosty-ai-msg:not(.is-typing)'))
                    .slice(-9, -1)
                    .map(row => ({
                        role: row.classList.contains('is-user') ? 'user' : 'assistant',
                        content: row.querySelector('.frosty-ai-bubble')?.textContent?.trim() || ''
                    }))
                    .filter(turn => turn.content.length > 0);

                const response = await fetch('/api/ai/chat', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': antiforgeryToken()
                    },
                    body: JSON.stringify({ prompt: prompt, conversationHistory: conversationHistory, pageContext: getPageContext() })
                });

                const data = await response.json().catch(() => null);
                typing.remove();

                if (!response.ok || !data || data.success === false) {
                    throw new Error((data && data.message) || 'Frosty AI chưa thể trả lời lúc này.');
                }

                const bubble = addMessage(data.textResponse || 'Mình chưa có câu trả lời phù hợp.', 'bot');
                if (Array.isArray(data.suggestedGames) && data.suggestedGames.length) {
                    renderCards(bubble, data.suggestedGames);
                }
                if (data.source) {
                    bubble.dataset.source = data.source;
                }
            } catch (error) {
                typing.remove();
                addMessage(error.message || 'Mình đang gặp sự cố kết nối. Bạn thử lại sau nhé!', 'bot');
            } finally {
                busy = false;
                sendButton.disabled = false;
                input.focus();
            }
        }

        toggle.addEventListener('click', () => setOpen(!opened));
        closeButton?.addEventListener('click', () => setOpen(false));

        const chips = document.getElementById('frostyAiChips');
        document.querySelectorAll('[data-ai-chip]').forEach(chip => {
            chip.addEventListener('click', () => submitPrompt(chip.getAttribute('data-ai-chip') || chip.textContent));
        });

        if (chips) {
            let activePointerId = null;
            let pointerStartX = 0;
            let scrollStartX = 0;
            let dragging = false;
            let suppressClick = false;

            chips.addEventListener('pointerdown', event => {
                if (event.pointerType !== 'mouse' || event.button !== 0) return;
                activePointerId = event.pointerId;
                pointerStartX = event.clientX;
                scrollStartX = chips.scrollLeft;
                dragging = false;
            });

            chips.addEventListener('pointermove', event => {
                if (event.pointerId !== activePointerId) return;
                const deltaX = event.clientX - pointerStartX;
                if (!dragging && Math.abs(deltaX) > 5) {
                    dragging = true;
                    chips.classList.add('is-dragging');
                    chips.setPointerCapture(event.pointerId);
                }
                if (dragging) {
                    chips.scrollLeft = scrollStartX - deltaX;
                    event.preventDefault();
                }
            });

            const endChipDrag = event => {
                if (event.pointerId !== activePointerId) return;
                if (dragging) {
                    suppressClick = true;
                    setTimeout(() => { suppressClick = false; }, 0);
                }
                dragging = false;
                chips.classList.remove('is-dragging');
                activePointerId = null;
            };

            chips.addEventListener('pointerup', endChipDrag);
            chips.addEventListener('pointercancel', endChipDrag);
            chips.addEventListener('click', event => {
                if (!suppressClick) return;
                event.preventDefault();
                event.stopImmediatePropagation();
                suppressClick = false;
            }, true);

            chips.addEventListener('wheel', event => {
                if (Math.abs(event.deltaY) <= Math.abs(event.deltaX)) return;
                chips.scrollLeft += event.deltaY;
                event.preventDefault();
            }, { passive: false });

            chips.addEventListener('keydown', event => {
                if (event.key === 'ArrowRight' || event.key === 'ArrowLeft') {
                    chips.scrollBy({ left: event.key === 'ArrowRight' ? 160 : -160, behavior: 'smooth' });
                }
            });
        }

        form.addEventListener('submit', event => {
            event.preventDefault();
            const value = input.value.trim();
            if (!value) return;
            input.value = '';
            input.style.height = 'auto';
            submitPrompt(value);
        });

        input.addEventListener('keydown', event => {
            if (event.key === 'Enter' && !event.shiftKey) {
                event.preventDefault();
                form.requestSubmit();
            }
        });

        input.addEventListener('input', () => {
            input.style.height = 'auto';
            input.style.height = Math.min(input.scrollHeight, 96) + 'px';
        });

        document.addEventListener('keydown', event => {
            if (event.key === 'Escape' && opened) setOpen(false);
        });
    }

    function initDetailTools() {
        const tools = document.querySelector('[data-ai-tools]');
        if (!tools) return;

        const gameId = Number(tools.getAttribute('data-game-id') || 0);
        if (!gameId) return;

        const summarizeButton = tools.querySelector('[data-ai-summarize]');
        const reviewResult = tools.querySelector('[data-ai-review-result]');
        const reviewLoading = tools.querySelector('[data-ai-review-loading]');
        const reviewBody = tools.querySelector('[data-ai-review-body]');
        const reviewError = tools.querySelector('[data-ai-review-error]');
        const prosText = tools.querySelector('[data-ai-pros]');
        const consText = tools.querySelector('[data-ai-cons]');
        const conclusionText = tools.querySelector('[data-ai-conclusion]');
        const reviewSource = tools.querySelector('[data-ai-review-source]');

        function showReviewState(state) {
            if (!reviewResult) return;
            reviewResult.hidden = false;
            if (reviewLoading) reviewLoading.hidden = state !== 'loading';
            if (reviewBody) reviewBody.hidden = state !== 'ready';
            if (reviewError) reviewError.hidden = state !== 'error';
        }

        summarizeButton?.addEventListener('click', async () => {
            if (summarizeButton.disabled) return;
            summarizeButton.disabled = true;
            showReviewState('loading');

            try {
                const response = await fetch('/api/ai/summarize-reviews?gameId=' + encodeURIComponent(gameId), {
                    method: 'POST',
                    headers: { 'RequestVerificationToken': antiforgeryToken() }
                });
                const data = await response.json().catch(() => null);

                if (!response.ok || !data) {
                    throw new Error((data && data.message) || 'Chưa thể tóm tắt đánh giá.');
                }

                if (prosText) prosText.textContent = data.pros || '—';
                if (consText) consText.textContent = data.cons || '—';
                if (conclusionText) conclusionText.textContent = data.conclusion || '—';
                if (reviewSource) {
                    const isGemini = (data.source || '').toLowerCase() === 'gemini';
                    reviewSource.textContent = isGemini ? 'Gemini AI' : 'Local Engine';
                    reviewSource.classList.toggle('is-gemini', isGemini);
                    reviewSource.title = data.reviewCount
                        ? 'Tổng hợp từ ' + data.reviewCount + ' đánh giá gần nhất'
                        : '';
                }
                showReviewState('ready');
            } catch (error) {
                if (reviewError) reviewError.textContent = error.message || 'Chưa thể tóm tắt đánh giá.';
                showReviewState('error');
            } finally {
                summarizeButton.disabled = false;
            }
        });

        const modal = document.getElementById('aiSpecsModal');
        if (!modal) return;

        const openButton = tools.querySelector('[data-ai-open-specs]');
        const checkButton = modal.querySelector('[data-ai-check-specs]');
        const resultBox = modal.querySelector('[data-ai-specs-result]');
        const badge = modal.querySelector('[data-ai-specs-badge]');
        const resultText = modal.querySelector('[data-ai-specs-text]');

        function openModal() {
            modal.classList.remove('hidden');
            document.body.classList.add('ai-modal-open');
            updateGpuNote(gpuSelect?.value);
            checkButton?.focus();
        }

        function closeModal() {
            modal.classList.add('hidden');
            document.body.classList.remove('ai-modal-open');
        }

        openButton?.addEventListener('click', openModal);
        modal.querySelectorAll('[data-ai-specs-close]').forEach(element => {
            element.addEventListener('click', closeModal);
        });

        document.addEventListener('keydown', event => {
            if (event.key === 'Escape' && !modal.classList.contains('hidden')) closeModal();
        });

        const statusLabels = { Green: 'Mượt 60+ FPS', Yellow: 'Trung bình', Red: 'Yếu' };
        const autoButton = modal.querySelector('[data-ai-autodetect]');
        const detectHint = modal.querySelector('[data-ai-detect-hint]');
        const gpuNote = modal.querySelector('[data-ai-gpu-note]');
        const cpuSelect = modal.querySelector('[data-ai-cpu]');
        const gpuSelect = modal.querySelector('[data-ai-gpu]');
        const ramSelect = modal.querySelector('[data-ai-ram]');
        ensureGpuOptions(gpuSelect);

        function updateGpuNote(value) {
            if (!gpuNote) return;
            const onboard = isOnboardGpu(value);
            gpuNote.hidden = !onboard;
            if (onboard) {
                gpuNote.textContent = '💡 Đã nhận diện Card Onboard (Intel/AMD). Nếu máy bạn có Card rời NVIDIA GeForce RTX 2050 / RTX Series, vui lòng chọn đúng Card rời trong danh sách bên dưới để AI đánh giá FPS chuẩn nhất!';
            }
        }

        async function runSpecsCheck() {
            if (checkButton?.disabled) return;
            if (checkButton) checkButton.disabled = true;
            if (autoButton) autoButton.disabled = true;

            const cpu = cpuSelect?.value || '';
            const gpu = gpuSelect?.value || '';
            const ramGb = Number(ramSelect?.value || 0);
            updateGpuNote(gpu);

            if (resultBox) resultBox.hidden = false;
            if (badge) {
                badge.textContent = 'Đang phân tích…';
                badge.className = 'ai-specs-badge is-loading';
            }
            if (resultText) resultText.textContent = 'Frosty AI đang so sánh cấu hình của bạn với yêu cầu của game…';

            try {
                const response = await fetch('/api/ai/check-specs', {
                    method: 'POST',
                    headers: {
                        'Content-Type': 'application/json',
                        'RequestVerificationToken': antiforgeryToken()
                    },
                    body: JSON.stringify({
                        gameId: gameId,
                        cpu: cpu,
                        gpu: gpu,
                        ramGb: ramGb,
                        pageContext: getPageContext()
                    })
                });
                const data = await response.json().catch(() => null);

                if (!response.ok || !data) {
                    throw new Error((data && data.message) || 'Chưa thể kiểm tra cấu hình.');
                }

                const specs = data.specsResult || {};
                const status = specs.status || 'Yellow';
                if (badge) {
                    badge.textContent = statusLabels[status] || 'Trung bình';
                    badge.className = 'ai-specs-badge is-' + status.toLowerCase();
                }
                if (resultText) {
                    resultText.textContent = specs.analysisText || data.textResponse || '—';
                }
            } catch (error) {
                if (badge) {
                    badge.textContent = 'Lỗi';
                    badge.className = 'ai-specs-badge is-red';
                }
                if (resultText) resultText.textContent = error.message || 'Chưa thể kiểm tra cấu hình.';
            } finally {
                if (checkButton) checkButton.disabled = false;
                if (autoButton) autoButton.disabled = false;
            }
        }

        checkButton?.addEventListener('click', runSpecsCheck);

        autoButton?.addEventListener('click', async () => {
            if (autoButton.disabled) return;
            autoButton.disabled = true;
            const previous = autoButton.textContent;
            autoButton.textContent = 'Đang quét GPU…';

            const detected = await autoDetectSpecs();
            const cpuLabel = detected.cores > 0
                ? detected.cores + ' nhân (auto-detect)'
                : 'CPU auto-detect';
            pickSelectValue(cpuSelect, cpuLabel, cpuLabel);

            const cleanGpu = detected.cleanGpu || cleanGpuName(detected.renderer || detected.gpu);
            const gpuMatch = matchGpuOption(cleanGpu);
            if (gpuMatch) {
                pickSelectValue(gpuSelect, gpuMatch);
            } else if (cleanGpu) {
                pickSelectValue(gpuSelect, cleanGpu, cleanGpu);
            }

            pickRamOption(ramSelect, detected.ramGb || 8);
            updateGpuNote(gpuSelect?.value);

            if (detectHint) {
                detectHint.hidden = false;
                const ramText = detected.ramGb > 0 ? '~' + detected.ramGb + ' GB' : 'không xác định';
                let hint = 'Đã quét: ' + (detected.cores || '?') + ' nhân CPU · RAM ' + ramText +
                    ' · GPU ' + (cleanGpu || 'không xác định') +
                    (detected.via ? ' (nguồn: ' + detected.via + ')' : '');
                if (!detected.hasDiscrete) {
                    hint += ' ⚠ Trình duyệt chỉ phơi bày card tích hợp; nếu có card rời, hãy chọn thủ công ở ô GPU.';
                }
                detectHint.textContent = hint;
            }

            autoButton.textContent = previous;
            autoButton.disabled = false;
            if (detectHint) detectHint.textContent += ' Hãy kiểm tra/chọn CPU và GPU rồi bấm “Check ngay” để đánh giá.';
        });

        gpuSelect?.addEventListener('change', () => updateGpuNote(gpuSelect.value));
    }

    function boot() {
        initWidget();
        initDetailTools();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', boot);
    } else {
        boot();
    }
})();
