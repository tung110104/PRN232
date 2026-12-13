const DEFAULT_API_BASE = "https://localhost:7100";
const APP_VERSION = "5";

function pageUrl(path) {
    const [base, hash] = path.split("#");
    const sep = base.includes("?") ? "&" : "?";
    return `${base}${sep}v=${APP_VERSION}${hash ? "#" + hash : ""}`;
}

const BANK_CONFIG = {
    bankId: "TPB",
    bankName: "TPBank",
    accountNo: "80327076899",
    accountName: "NGUYEN MANH TUNG"
};

function resolveVietQrBankId(bankName) {
    const raw = String(bankName || "").trim().toLowerCase().replace(/\s+/g, "");
    if (!raw) return BANK_CONFIG.bankId;
    const map = {
        tpbank: "TPB", tpb: "TPB", tienphongbank: "TPB",
        vietcombank: "VCB", vcb: "VCB",
        mbbank: "MB", mb: "MB",
        techcombank: "TCB", tcb: "TCB",
        bidv: "BIDV",
        vietinbank: "ICB", icb: "ICB",
        acb: "ACB",
        vpbank: "VPB", vpb: "VPB",
        sacombank: "STB", stb: "STB",
        agribank: "VBA", vba: "VBA",
        vib: "VIB",
        shb: "SHB",
        hdbank: "HDB", hdb: "HDB",
        ocb: "OCB",
        msb: "MSB",
        seabank: "SEAB"
    };
    return map[raw] || bankName.trim().toUpperCase();
}

function buildVietQrUrl(amount, addInfo, bankInfo = null) {
    const cleanAmount = Math.max(0, Math.round(Number(amount || 0)));
    const bankId = bankInfo?.bankName ? resolveVietQrBankId(bankInfo.bankName) : BANK_CONFIG.bankId;
    const accountNo = bankInfo?.accountNo || BANK_CONFIG.accountNo;
    const accountName = bankInfo?.accountName || BANK_CONFIG.accountName;
    return `https://img.vietqr.io/image/${bankId}-${accountNo}-compact2.png`
        + `?amount=${cleanAmount}`
        + `&addInfo=${encodeURIComponent(addInfo || "")}`
        + `&accountName=${encodeURIComponent(accountName)}`;
}

function getApiBase() {
    return localStorage.getItem("sfb_api_base") || DEFAULT_API_BASE;
}

function setApiBase(url) {
    localStorage.setItem("sfb_api_base", url.replace(/\/+$/, ""));
}

function getAuth() {
    const token = localStorage.getItem("sfb_token");
    const userJson = localStorage.getItem("sfb_user");
    return {
        token,
        user: userJson ? JSON.parse(userJson) : null
    };
}

function saveAuth(authResponse) {
    localStorage.setItem("sfb_token", authResponse.accessToken);
    localStorage.setItem("sfb_user", JSON.stringify(authResponse.user));
}

function updateStoredUser(partial) {
    const { user } = getAuth();
    if (!user) return;
    localStorage.setItem("sfb_user", JSON.stringify({ ...user, ...partial }));
}

function logout() {
    localStorage.removeItem("sfb_token");
    localStorage.removeItem("sfb_user");
    window.location.href = pageUrl("/index.html");
}

function requireAuth(allowedRoles = null) {
    const { token, user } = getAuth();
    if (!token || !user) {
        window.location.href = pageUrl("/login.html");
        return null;
    }
    if (allowedRoles && !allowedRoles.includes(user.role)) {
        window.location.href = pageUrl("/index.html");
        return null;
    }
    return user;
}

async function apiFetch(path, options = {}) {
    const { token } = getAuth();
    const headers = {
        "Content-Type": "application/json",
        ...(options.headers || {})
    };
    if (token) {
        headers["Authorization"] = `Bearer ${token}`;
    }

    let res;
    try {
        res = await fetch(`${getApiBase()}${path}`, { ...options, headers });
    } catch (networkErr) {
        if (!localStorage.getItem("sfb_api_base") && getApiBase() === DEFAULT_API_BASE) {
            try {
                res = await fetch(`http://localhost:5100${path}`, { ...options, headers });
                setApiBase("http://localhost:5100");
            } catch {
                throw new Error("Không kết nối được SportsFieldBooking.API (https://localhost:7100 hoặc http://localhost:5100). Hãy chắc chắn bạn đã chạy cả SportsFieldBooking.API!");
            }
        } else {
            throw new Error(`Không kết nối được API tại ${getApiBase()}. Hãy kiểm tra SportsFieldBooking.API đã chạy chưa.`);
        }
    }

    if (res.status === 401) {
        localStorage.removeItem("sfb_token");
        localStorage.removeItem("sfb_user");
        if (!window.location.pathname.endsWith("login.html")) {
            window.location.href = pageUrl("/login.html");
        }
        throw new Error("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
    }

    if (res.status === 204) return null;

    const text = await res.text();
    let data = null;
    try { data = text ? JSON.parse(text) : null; } catch { data = text; }

    if (!res.ok) {
        let msg = data?.message || data?.title;
        if (!msg && data?.errors) {
            msg = Object.values(data.errors).flat().join(" ");
        }
        if (!msg) msg = typeof data === "string" ? data : `Lỗi HTTP ${res.status}`;
        throw new Error(msg);
    }
    return data;
}

function formatVnd(amount) {
    return Number(amount || 0).toLocaleString("vi-VN") + " đ";
}

function getLocalDateStr(d = new Date()) {
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
}

function normalizeHm(timeStr) {
    if (!timeStr) return "00:00";
    const parts = String(timeStr).split(":");
    return `${String(parts[0] || "0").padStart(2, "0")}:${String(parts[1] || "0").padStart(2, "0")}`;
}

function escapeHtml(str) {
    return String(str ?? "")
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#39;");
}

function getTierInfo(lifetimePoints) {
    const pts = Number(lifetimePoints || 0);
    if (pts >= 5000) return { name: "Kim cương", discount: 10, badge: "bg-info text-dark" };
    if (pts >= 2000) return { name: "Vàng", discount: 5, badge: "bg-warning text-dark" };
    if (pts >= 500) return { name: "Bạc", discount: 3, badge: "bg-secondary" };
    return { name: "Thường", discount: 0, badge: "bg-light text-dark border" };
}

function copyText(text, btnEl) {
    navigator.clipboard.writeText(text).then(() => {
        const icon = btnEl?.querySelector("i");
        if (icon) {
            const old = icon.className;
            icon.className = "bi bi-check-lg text-success";
            setTimeout(() => { icon.className = old; }, 1500);
        }
    });
}

function showAlert(containerId, message, type = "danger") {
    const el = document.getElementById(containerId);
    if (!el) return;
    const icon = type === "success" ? "bi-check-circle-fill"
        : type === "warning" ? "bi-exclamation-triangle-fill"
        : type === "info" ? "bi-info-circle-fill"
        : "bi-x-circle-fill";
    el.innerHTML = `<div class="alert alert-${type} alert-dismissible fade show d-flex align-items-center gap-2 rounded-3 shadow-sm" role="alert">
        <i class="bi ${icon}"></i>
        <div>${message}</div>
        <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
    </div>`;
}

function renderNavbar(activePage = "") {
    const { user } = getAuth();
    const role = user?.role;

    let roleLinks = `
        <li class="nav-item"><a class="nav-link ${activePage === 'home' ? 'active' : ''}" href="${pageUrl('/index.html')}"><i class="bi bi-search me-1"></i>Tìm sân</a></li>
    `;

    if (user) {
        if (role === "Customer" || role === "Admin" || role === "Owner") {
            roleLinks += `
                <li class="nav-item"><a class="nav-link ${activePage === 'bookings' ? 'active' : ''}" href="${pageUrl('/my-bookings.html')}"><i class="bi bi-calendar2-check me-1"></i>Lịch đặt</a></li>
                <li class="nav-item"><a class="nav-link ${activePage === 'wallet' ? 'active' : ''}" href="${pageUrl('/wallet.html')}"><i class="bi bi-wallet2 me-1"></i>Ví &amp; Điểm</a></li>
            `;
        }
        if (role === "Owner") {
            roleLinks += `
                <li class="nav-item"><a class="nav-link ${activePage === 'owner' ? 'active' : ''}" href="${pageUrl('/owner.html')}"><i class="bi bi-building-gear me-1"></i>Quản lý sân</a></li>
            `;
        }
        if (role === "Admin" || role === "SuperAdmin") {
            roleLinks += `
                <li class="nav-item"><a class="nav-link ${activePage === 'admin' ? 'active' : ''}" href="${pageUrl('/admin.html')}"><i class="bi bi-shield-lock me-1"></i>${role === 'SuperAdmin' ? 'Cấp quyền Admin' : 'Quản trị'}</a></li>
            `;
        }
    }

    const authArea = user
        ? `<ul class="navbar-nav align-items-lg-center gap-1">
                <li class="nav-item">
                    <a class="nav-link ${activePage === 'profile' ? 'active' : ''}" href="${pageUrl('/profile.html')}" title="Hồ sơ cá nhân">
                        <i class="bi bi-person-circle me-1"></i>${escapeHtml(user.fullName)}
                        ${role === "SuperAdmin" ? `<span class="badge bg-danger ms-1">SUPER</span>`
                          : role === "Admin" ? `<span class="badge bg-warning text-dark ms-1">ADMIN</span>`
                          : role === "Owner" ? `<span class="badge bg-info text-dark ms-1">OWNER</span>` : ""}
                    </a>
                </li>
                <li class="nav-item">
                    <a class="nav-link text-white-50" href="#" onclick="logout(); return false;" title="Đăng xuất">
                        <i class="bi bi-box-arrow-right"></i> Thoát
                    </a>
                </li>
           </ul>`
        : `<div class="d-flex gap-2">
                <a class="btn btn-sm btn-outline-light rounded-pill px-3" href="${pageUrl('/login.html')}">Đăng nhập</a>
                <a class="btn btn-sm btn-light text-success fw-semibold rounded-pill px-3" href="${pageUrl('/login.html#register')}">Đăng ký</a>
           </div>`;

    const navHtml = `
    <nav class="navbar navbar-expand-lg navbar-dark sfb-navbar sticky-top mb-4">
        <div class="container">
            <a class="navbar-brand" href="${pageUrl('/index.html')}">
                <i class="bi bi-dribbble"></i> SportBooking
            </a>
            <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#mainNav">
                <span class="navbar-toggler-icon"></span>
            </button>
            <div class="collapse navbar-collapse" id="mainNav">
                <ul class="navbar-nav me-auto gap-1">${roleLinks}</ul>
                <div class="d-flex align-items-center gap-2 mt-2 mt-lg-0">
                    <button class="btn btn-sm btn-outline-light rounded-circle" onclick="promptApiUrl()" title="Cấu hình API URL (${getApiBase()})">
                        <i class="bi bi-gear"></i>
                    </button>
                    ${authArea}
                </div>
            </div>
        </div>
    </nav>`;

    const placeholder = document.getElementById("navbar-placeholder");
    if (placeholder) placeholder.innerHTML = navHtml;

    renderFooter();
}

function renderFooter() {
    if (document.querySelector(".sfb-footer")) return;
    const footer = document.createElement("footer");
    footer.className = "sfb-footer py-3 mt-5";
    footer.innerHTML = `
        <div class="container d-flex flex-column flex-md-row justify-content-between align-items-center gap-2">
            <div><strong class="text-dark"><i class="bi bi-dribbble text-success"></i> SportBooking</strong> — Hệ thống đặt sân thể thao (PRN232)</div>
            <div class="small">API: <code>${getApiBase()}</code></div>
        </div>`;
    document.body.appendChild(footer);
}

function promptApiUrl() {
    const current = getApiBase();
    const next = prompt("Nhập Base URL của SportsFieldBooking.API (mặc định https://localhost:7100):", current);
    if (next && next.trim()) {
        setApiBase(next.trim());
        location.reload();
    }
}
