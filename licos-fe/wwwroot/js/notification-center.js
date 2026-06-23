// Lấy config từ window (inject từ backend)
const licosConfig = window.LicosConfig || {};
// Base URL backend (loại bỏ dấu / cuối)
const backendBaseUrl = (licosConfig.backendBaseUrl || "").replace(/\/$/, "");
// Access token (nếu có)
const accessToken = (licosConfig.accessToken || "").trim();

const API_BASE = backendBaseUrl ? `${backendBaseUrl}/api/notification` : "/api/notification";
const HUB_URL = backendBaseUrl ? `${backendBaseUrl}/notificationHub` : "/notificationHub";

const PAGE_SIZE = 5;
const COLLAPSED_COUNT = 5;

let isExpanded = false;
let currentPage = 1;
let hasMore = true;
let notificationConnection = null;

// Quản lý group SignalR (competition)
const requestedCompetitionGroupIds = new Set();
const joinedCompetitionGroupIds = new Set();

const listContainer = document.getElementById("notificationCenterList");
const badge = document.getElementById("notificationCount");
const bell = document.getElementById("notificationBellBtn");

function getAuthHeaders() {
    if (!accessToken) {
        return {};
    }

    return {
        Authorization: `Bearer ${accessToken}`
    };
}

function normalizeCompetitionId(competitionId) {
    if (typeof competitionId !== "string") {
        return "";
    }

    return competitionId.trim().toLowerCase();
}

function isConnected() {
    return !!notificationConnection
        && typeof signalR !== "undefined"
        && notificationConnection.state === signalR.HubConnectionState.Connected;
}

async function syncCompetitionGroupSubscriptions() {
    if (!isConnected()) {
        return;
    }

    for (const competitionId of requestedCompetitionGroupIds) {
        if (joinedCompetitionGroupIds.has(competitionId)) {
            continue;
        }

        try {
            await notificationConnection.invoke("JoinCompetitionGroup", competitionId);
            joinedCompetitionGroupIds.add(competitionId);
        } catch (error) {
            console.error("Failed to join competition group:", competitionId, error);
        }
    }

    for (const competitionId of Array.from(joinedCompetitionGroupIds)) {
        if (requestedCompetitionGroupIds.has(competitionId)) {
            continue;
        }

        try {
            await notificationConnection.invoke("LeaveCompetitionGroup", competitionId);
            joinedCompetitionGroupIds.delete(competitionId);
        } catch (error) {
            console.error("Failed to leave competition group:", competitionId, error);
        }
    }
}

function dispatchCompetitionConfigUpdated(payload) {
    const detail = payload || {};

    window.dispatchEvent(new CustomEvent("competition-config-updated", { detail }));
    window.dispatchEvent(new CustomEvent("licos:competition-configuration-updated", { detail }));
}

const notificationCallbacks = {};

function exposeNotificationHubApi() {
    const existingApi = window.LicosNotificationHub || {};

    existingApi.subscribeCompetitionConfiguration = (competitionId) => {
        const normalized = normalizeCompetitionId(competitionId);
        if (!normalized) {
            return;
        }

        requestedCompetitionGroupIds.add(normalized);
        void syncCompetitionGroupSubscriptions();
    };

    existingApi.unsubscribeCompetitionConfiguration = (competitionId) => {
        const normalized = normalizeCompetitionId(competitionId);
        if (!normalized) {
            return;
        }

        requestedCompetitionGroupIds.delete(normalized);
        void syncCompetitionGroupSubscriptions();
    };

    existingApi.isConnected = () => isConnected();

    existingApi.onNotification = (type, callback) => {
        if (!notificationCallbacks[type]) {
            notificationCallbacks[type] = [];
        }
        notificationCallbacks[type].push(callback);
    };

    window.LicosNotificationHub = existingApi;
}

function clearNotificationList() {
    if (!listContainer) {
        return;
    }

    listContainer.innerHTML = "";
}

function setEmptyNotificationState() {
    if (!listContainer) {
        return;
    }

    listContainer.innerHTML = '<div class="no-noti">Không có thông báo nào.</div>';
}

function createNotificationElement(notification, template) {
    const clone = template.content.cloneNode(true);
    const item = clone.querySelector(".notif-item");
    const dot = clone.querySelector(".unread-dot");
    const textNode = clone.querySelector(".notif-text");
    const dateNode = clone.querySelector(".date");

    if (!item || !textNode || !dateNode) {
        return null;
    }

    const content = notification?.content ?? notification?.message ?? "";
    const createdAt = notification?.createdAt;
    const unread = !notification?.isRead;

    textNode.textContent = String(content);
    dateNode.textContent = formatNotificationDate(createdAt);

    item.classList.toggle("unread", unread);
    if (dot) {
        dot.classList.toggle("hidden", !unread);
    }

    const notificationId = notification?.notificationId;
    if (notificationId) {
        item.addEventListener("click", async () => {
            if (!item.classList.contains("unread")) {
                return;
            }

            await markNotificationAsRead(item, notificationId);
        });
    }

    return clone;
}

function applyCollapsedVisibility() {
    if (!listContainer || isExpanded) {
        return;
    }

    const items = Array.from(listContainer.querySelectorAll(".notif-item"));
    items.forEach((item, idx) => {
        item.style.display = idx < COLLAPSED_COUNT ? "flex" : "none";
    });
}

function appendNotifications(notifications) {
    if (!listContainer) {
        return;
    }

    const template = document.getElementById("notif-template");
    if (!(template instanceof HTMLTemplateElement)) {
        return;
    }

    notifications.forEach((notification) => {
        const element = createNotificationElement(notification, template);
        if (element) {
            listContainer.appendChild(element);
        }
    });

    applyCollapsedVisibility();
    updateBadge();
}

async function loadNotifications(page = 1) {
    if (!listContainer) {
        return;
    }

    try {
        const response = await fetch(`${API_BASE}/GetMyNotifications?page=${page}&pageSize=${PAGE_SIZE}`, {
            headers: getAuthHeaders(),
            credentials: "include"
        });

        if (!response.ok) {
            if (response.status === 401 || response.status === 403) {
                clearNotificationList();
                setEmptyNotificationState();
                return;
            }

            throw new Error(`Request failed: ${response.status}`);
        }

        const data = await response.json();
        const notifications = Array.isArray(data?.notifications)
            ? data.notifications
            : (Array.isArray(data) ? data : []);

        if (page === 1) {
            clearNotificationList();
            hasMore = true;
            currentPage = 1;
            isExpanded = false;
        }

        if (notifications.length === 0 && page === 1) {
            setEmptyNotificationState();
            hasMore = false;
            updateBadge();
            return;
        }

        appendNotifications(notifications);
        hasMore = notifications.length >= PAGE_SIZE;
    } catch (error) {
        console.error("Load notifications error:", error);
    }
}

async function loadUnreadCount() {
    if (!badge) {
        return;
    }

    try {
        const response = await fetch(`${API_BASE}/unread-count`, {
            headers: getAuthHeaders(),
            credentials: "include"
        });

        if (!response.ok) {
            if (response.status === 401 || response.status === 403) {
                badge.classList.add("hidden");
                return;
            }

            throw new Error(`Request failed: ${response.status}`);
        }

        const count = await response.json();
        const unreadCount = Number.isFinite(count) ? count : 0;

        badge.textContent = unreadCount > 9 ? "9+" : String(unreadCount);
        badge.classList.toggle("hidden", unreadCount <= 0);

        const unreadTab = document.querySelector(".tab-pill[onclick*=\"unread\"]");
        if (unreadTab) {
            const tabCount = unreadCount > 0 ? `(${unreadCount})` : "";
            unreadTab.textContent = `Chưa đọc${tabCount}`;
        }
    } catch (error) {
        console.error("Load unread count error:", error);
    }
}

function updateUnreadTabCount() {
    const unreadCount = listContainer
        ? listContainer.querySelectorAll(".notif-item.unread").length
        : 0;
    const unreadTab = document.querySelector(".tab-pill[onclick*=\"unread\"]");

    if (unreadTab) {
        unreadTab.textContent = `Chưa đọc(${unreadCount})`;
    }
}

function updateBadge() {
    void loadUnreadCount();
}

async function markNotificationAsRead(itemElement, notificationId) {
    try {
        const response = await fetch(`${API_BASE}/${notificationId}/read`, {
            method: "PUT",
            headers: getAuthHeaders(),
            credentials: "include"
        });

        if (!response.ok) {
            if (response.status === 401 || response.status === 403) {
                return;
            }

            throw new Error(`Request failed: ${response.status}`);
        }

        itemElement.classList.remove("unread");
        const dot = itemElement.querySelector(".unread-dot");
        if (dot) {
            dot.classList.add("hidden");
        }

        updateBadge();
    } catch (error) {
        console.error("Mark read error:", error);
    }
}

async function markAllRead() {
    try {
        const response = await fetch(`${API_BASE}/read-all`, {
            method: "PUT",
            headers: getAuthHeaders(),
            credentials: "include"
        });

        if (!response.ok) {
            throw new Error(`Request failed: ${response.status}`);
        }

        document.querySelectorAll(".notif-item").forEach((item) => {
            item.classList.remove("unread");
            const dot = item.querySelector(".unread-dot");
            if (dot) {
                dot.classList.add("hidden");
            }
        });

        updateBadge();
    } catch (error) {
        console.error("Mark all read error:", error);
    }
}

function prependNotification(notification) {
    if (!listContainer) {
        return;
    }

    const template = document.getElementById("notif-template");
    if (!(template instanceof HTMLTemplateElement)) {
        return;
    }

    const element = createNotificationElement(notification, template);
    if (!element) {
        return;
    }

    const emptyState = listContainer.querySelector(".no-noti");
    if (emptyState) {
        emptyState.remove();
    }

    listContainer.prepend(element);
    applyCollapsedVisibility();
    updateBadge();
}

function showToast(message) {
    const container = document.getElementById("toastContainer");
    if (!container || !message) {
        return;
    }

    const toast = document.createElement("div");
    toast.className = "toast";
    toast.textContent = String(message);

    container.appendChild(toast);
    setTimeout(() => toast.remove(), 3000);
}

function setTab(button, tabName) {
    document.querySelectorAll(".tab-pill").forEach((tabButton) => tabButton.classList.remove("active"));
    button?.classList.add("active");

    const items = document.querySelectorAll(".notif-item");
    if (tabName === "unread") {
        items.forEach((item) => {
            item.style.display = item.classList.contains("unread") ? "flex" : "none";
        });
    } else {
        items.forEach((item) => {
            item.style.display = "flex";
        });
    }

    updateUnreadTabCount();
}

function toggleNotifications() {
    const dropdown = document.getElementById("notificationDropdown");
    if (!dropdown) {
        return;
    }

    dropdown.classList.toggle("hidden");
}

function goSettings() {
    window.location.href = "/Notifications";
}

async function handleLoadMoreToggle() {
    if (!listContainer) {
        return;
    }

    const button = document.getElementById("loadMoreBtn");
    if (!(button instanceof HTMLButtonElement)) {
        return;
    }

    if (!isExpanded) {
        if (hasMore) {
            currentPage += 1;
            await loadNotifications(currentPage);
        }

        listContainer.querySelectorAll(".notif-item").forEach((item) => {
            item.style.display = "flex";
        });
        button.textContent = "Thu gọn";
        isExpanded = true;
        return;
    }

    isExpanded = false;
    button.textContent = "Xem thêm thông báo";
    applyCollapsedVisibility();
}

// Lấy timezone user từ cookie (đã có UserTimeZoneHelper ở backend)
function getUserTimeZone() {
    const match = document.cookie
        .split(';')
        .map(c => c.trim())
        .find(c => c.startsWith('user_timezone='));

    if (match) {
        const tzId = decodeURIComponent(match.split('=')[1]);
        // Validate bằng cách thử tạo Intl.DateTimeFormat
        try {
            Intl.DateTimeFormat(undefined, { timeZone: tzId });
            return tzId;
        } catch {
            // Timezone không hợp lệ, fallback
        }
    }

    // Fallback: timezone của trình duyệt
    return Intl.DateTimeFormat().resolvedOptions().timeZone;
}

function formatNotificationDate(isoString) {
    if (!isoString) return "";

    const dateStr = String(isoString);

    const hasTimezone =
        dateStr.endsWith("Z") ||
        dateStr.includes("+") ||
        /-\d{2}:\d{2}$/.test(dateStr);

    const date = new Date(hasTimezone ? dateStr : dateStr + "Z");

    if (isNaN(date.getTime())) return "";

    const timeZone = getUserTimeZone();

    return new Intl.DateTimeFormat("vi-VN", {
        timeZone,
        year: "numeric",
        month: "2-digit",
        day: "2-digit",
        hour: "2-digit",
        minute: "2-digit",
        hour12: false
    }).format(date);
}

async function initSignalR() {
    if (typeof signalR === "undefined" || !HUB_URL) {
        return;
    }

    const hubOptions = accessToken
        ? { accessTokenFactory: () => accessToken }
        : { withCredentials: true };

    notificationConnection = new signalR.HubConnectionBuilder()
        .withUrl(HUB_URL, hubOptions)
        .withAutomaticReconnect()
        .build();

    notificationConnection.on("ReceiveNotification", (data) => {
        prependNotification(data);
        showToast(data?.content ?? data?.message ?? "");
        
        const type = data?.type;
        if (type && notificationCallbacks[type]) {
            notificationCallbacks[type].forEach(cb => {
                try {
                    cb(data);
                } catch (e) {
                    console.error("Error executing notification callback:", e);
                }
            });
        }
    });

    notificationConnection.on("competition-config-updated", (payload) => {
        dispatchCompetitionConfigUpdated(payload);
    });

    notificationConnection.on("CompetitionConfigUpdated", (payload) => {
        dispatchCompetitionConfigUpdated(payload);
    });

    notificationConnection.onreconnected(() => {
        void syncCompetitionGroupSubscriptions();
    });

    notificationConnection.onclose(() => {
        setTimeout(() => {
            if (!notificationConnection) {
                return;
            }

            notificationConnection.start()
                .then(() => syncCompetitionGroupSubscriptions())
                .catch((error) => console.error("SignalR reconnect error:", error));
        }, 3000);
    });

    try {
        await notificationConnection.start();
        await syncCompetitionGroupSubscriptions();
    } catch (error) {
        console.error("SignalR connection failed:", error);
    }
}

function init() {
    if (!bell) {
        return;
    }

    void loadNotifications();
    void loadUnreadCount();
    void initSignalR();
}

window.toggleNotifications = toggleNotifications;
window.setTab = setTab;
window.markAllRead = markAllRead;
window.handleLoadMoreToggle = handleLoadMoreToggle;
window.goSettings = goSettings;

exposeNotificationHubApi();
document.addEventListener("DOMContentLoaded", init);
