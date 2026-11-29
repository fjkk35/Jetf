(() => {
    const loginUrl = new URL("../api/Auth/login", window.location.href);
    const { open } = XMLHttpRequest.prototype;
    const groupKeyPrefix = "Knife4jSecurityParams";
    const globalKey = "Knife4jGlobalSecurityParameterObject";
    let pendingAuthorization = Promise.resolve();

    function isLoginUrl(url) {
        return url.origin === loginUrl.origin
            && url.pathname.toLowerCase() === loginUrl.pathname.toLowerCase();
    }

    // Knife4j v4.2.0 的 Authorize 頁與調試頁共用這兩個授權快取。
    async function authorize(app, value) {
        const instance = app.$store.state.globals.swaggerCurrentInstance;
        const scheme = instance?.securityArrs?.find(entry => entry.key === "Bearer" && entry.name === "Authorization");
        if (!scheme) return;

        const store = app.$localStore;
        const groupKey = groupKeyPrefix + instance.id;
        const [entries, global] = await Promise.all([store.getItem(groupKey), store.getItem(globalKey)]);
        const updatedEntries = (entries ?? instance.securityArrs)
            .map(entry => entry.id === scheme.id ? { ...entry, value } : entry);

        await store.setItem(globalKey, { ...global, [scheme.id]: value });
        await store.setItem(groupKey, updatedEntries);
        await app.$nextTick();

        const views = [app];
        for (const view of views) {
            views.push(...view.$children);
            if (view.$options.name === "Authorize") {
                const entry = view.securityArr?.find(entry => entry.id === scheme.id);
                if (entry) {
                    entry.value = value;
                    view.globalSecurityObject[scheme.id] = value;
                }
            }

            if (view.$options.name === "Debug" && view.api?.instanceId === instance.id
                && view.api.securityKeys?.includes(scheme.key)) {
                const headers = view.headerData.filter(header => header.name?.toLowerCase() === "authorization");
                if (headers.length === 0) {
                    view.initHeaderParameter();
                }
                for (const header of headers) {
                    header.content = value;
                }
            }
        }
    }

    function saveLoginToken() {
        if (this.status < 200 || this.status >= 300 || !this.responseURL
            || !isLoginUrl(new URL(this.responseURL))) return;

        const app = document.getElementById("app")?.__vue__;
        if (!app) return;

        const response = this.response;
        pendingAuthorization = pendingAuthorization.then(async () => {
            const body = response instanceof Blob ? await response.text() : response;
            let result;
            try {
                result = typeof body === "string" ? JSON.parse(body) : body;
            } catch {
                return;
            }

            if (result?.isSuccess === true && typeof result.data === "string"
                && /^[\w-]+\.[\w-]+\.[\w-]+$/.test(result.data)) {
                await authorize(app, "Bearer " + result.data);
            }
        }).catch(() => console.warn("Knife4j 無法更新全域授權。"));
    }

    XMLHttpRequest.prototype.open = function (method, url, ...options) {
        open.call(this, method, url, ...options);
        this.removeEventListener("load", saveLoginToken);
        if (String(method).toUpperCase() === "POST" && isLoginUrl(new URL(url, document.baseURI))) {
            this.addEventListener("load", saveLoginToken, { once: true });
        }
    };
})();
