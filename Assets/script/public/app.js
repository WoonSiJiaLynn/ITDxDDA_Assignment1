import { initializeApp } from "https://www.gstatic.com/firebasejs/13.4.0/firebase-app.js";
import {
  getDatabase,
  ref,
  get,
  set,
  push,
  update,
  onValue
} from "https://www.gstatic.com/firebasejs/13.4.0/firebase-database.js";
import {
  getAuth,
  createUserWithEmailAndPassword,
  signInWithEmailAndPassword,
  signOut,
  onAuthStateChanged
} from "https://www.gstatic.com/firebasejs/13.4.0/firebase-auth.js";

const firebaseConfig = {
  apiKey: "AIzaSyApXfbB9T-zsQrKdCAF9-Zo2cQ9Np4SWUc",
  authDomain: "dds-test-2026.firebaseapp.com",
  databaseURL: "https://dds-test-2026-default-rtdb.asia-southeast1.firebasedatabase.app",
  projectId: "dds-test-2026",
  storageBucket: "dds-test-2026.firebasestorage.app",
  messagingSenderId: "296457355286",
  appId: "1:296457355286:web:7489f6c005df5c56b47537",
  measurementId: "G-49MXM2LS4H"
};

const app = initializeApp(firebaseConfig);
const db = getDatabase(app);
const auth = getAuth(app);

// Place your product photos and A4 posters inside an "images/" folder next to index.html
const CATALOG = [
  {
    key: "chocolate",
    name: "Chocolate",
    brand: "TANGS Gourmet",
    category: "gourmet",
    icon: "🍫",
    productImage: "images/chocolate.png",
    posterImage: "images/poster_chocolate.jpeg",
    description: "Artisanal dark & milk praline assortment crafted for gifting and indulgence.",
    defaultPrice: 18.00
  },
  {
    key: "lipstick",
    name: "Lipstick",
    brand: "TANGS Beauty",
    category: "beauty",
    icon: "💄",
    productImage: "images/lipstick.png",
    posterImage: "images/poster_lipstick.jpeg",
    description: "Velvet satin pigment lipstick in TANGS signature crimson-rose shade.",
    defaultPrice: 36.00
  },
  {
    key: "travel_kit",
    name: "Travel kit",
    brand: "TANGS Voyage",
    category: "travel",
    icon: "🧳",
    productImage: "images/travel_kit.png",
    posterImage: "images/poster_travel_kit.jpeg",
    description: "Compact cabin-ready organizer pouch with refillable essentials.",
    defaultPrice: 48.00
  },
  {
    key: "flower_pot",
    name: "Flower pot",
    brand: "TANGS Home",
    category: "home",
    icon: "🪴",
    productImage: "images/flower_pot.png",
    posterImage: "images/poster_flower_pot.png",
    description: "Minimalist glazed ceramic planter to brighten living and desk spaces.",
    defaultPrice: 28.00
  }
];

// DOM References
const productGrid = document.getElementById("productGrid");
const categoryFilters = document.getElementById("categoryFilters");
const authDot = document.getElementById("authDot");
const userStatusText = document.getElementById("userStatusText");
const syncCardCopy = document.getElementById("syncCardCopy");
const syncStatusTag = document.getElementById("syncStatusTag");
const openAuthBtn = document.getElementById("openAuthBtn");
const logoutBtn = document.getElementById("logoutBtn");
const openCartBtn = document.getElementById("openCartBtn");
const cartBadge = document.getElementById("cartBadge");

const backdrop = document.getElementById("backdrop");
const authModal = document.getElementById("authModal");
const closeAuthBtn = document.getElementById("closeAuthBtn");
const authEmail = document.getElementById("authEmail");
const authPassword = document.getElementById("authPassword");
const loginSubmitBtn = document.getElementById("loginSubmitBtn");
const signupSubmitBtn = document.getElementById("signupSubmitBtn");
const authFeedback = document.getElementById("authFeedback");

const posterModal = document.getElementById("posterModal");
const posterModalTitle = document.getElementById("posterModalTitle");
const posterModalImg = document.getElementById("posterModalImg");
const posterMissingMsg = document.getElementById("posterMissingMsg");
const posterExpectedPath = document.getElementById("posterExpectedPath");
const closePosterBtn = document.getElementById("closePosterBtn");

const cartDrawer = document.getElementById("cartDrawer");
const closeCartBtn = document.getElementById("closeCartBtn");
const cartItemsContainer = document.getElementById("cartItemsContainer");
const cartTotalDisplay = document.getElementById("cartTotalDisplay");
const clearCartBtn = document.getElementById("clearCartBtn");
const checkoutBtn = document.getElementById("checkoutBtn");

const receiptModal = document.getElementById("receiptModal");
const closeReceiptBtn = document.getElementById("closeReceiptBtn");
const doneReceiptBtn = document.getElementById("doneReceiptBtn");
const receiptDetails = document.getElementById("receiptDetails");
const toastEl = document.getElementById("toast");

let currentUser = null;
let unsubscribeUserListener = null;
let selectedCategory = "all";
const cardQuantities = {
  chocolate: 1,
  lipstick: 1,
  travel_kit: 1,
  flower_pot: 1
};

let liveCartState = {
  items: {},
  totalCartAmount: 0
};

function renderCatalog() {
  const filtered = selectedCategory === "all"
    ? CATALOG
    : CATALOG.filter((item) => item.category === selectedCategory);

  productGrid.innerHTML = filtered.map((item) => {
    const syncedPrice = liveCartState.items[item.key]?.unitPrice || item.defaultPrice;
    const qty = cardQuantities[item.key] || 1;

    return `
      <article class="product-card">
        <div class="product-visual" data-open-poster="${item.key}" title="Click to view A4 AR Poster">
          <span class="product-badge">${item.category}</span>
          <img
            src="${item.productImage}"
            alt="${item.name}"
            onerror="this.style.display='none'; this.nextElementSibling.style.display='flex';"
          />
          <div class="product-fallback">
            <span class="icon">${item.icon}</span>
            <small style="color: var(--muted);">Add <code>${item.productImage}</code></small>
          </div>
          <span class="poster-hint-badge">View A4 Poster</span>
        </div>
        <div class="product-body">
          <div class="product-brand">${item.brand}</div>
          <h3 class="product-title">${item.name}</h3>
          <p class="product-desc">${item.description}</p>
          <div class="product-price">S$${syncedPrice.toFixed(2)}</div>
          <div class="card-controls">
            <div class="qty-stepper">
              <button type="button" data-action="dec" data-key="${item.key}" aria-label="Decrease quantity">−</button>
              <span id="card-qty-${item.key}">${qty}</span>
              <button type="button" data-action="inc" data-key="${item.key}" aria-label="Increase quantity">+</button>
            </div>
            <button type="button" class="btn btn-primary" data-action="add" data-key="${item.key}">
              Add to Bag
            </button>
          </div>
        </div>
      </article>
    `;
  }).join("");
}

// Open A4 Poster Modal when clicking a product photo
function openPosterForProduct(key) {
  const product = CATALOG.find((p) => p.key === key);
  if (!product) return;

  posterModalTitle.textContent = `${product.name} — A4 AR Poster`;
  posterExpectedPath.textContent = product.posterImage;
  posterMissingMsg.style.display = "none";
  posterModalImg.style.display = "block";

  posterModalImg.onerror = () => {
    posterModalImg.style.display = "none";
    posterMissingMsg.style.display = "block";
  };

  posterModalImg.src = product.posterImage;
  openModal(posterModal);
}

categoryFilters.addEventListener("click", (e) => {
  const btn = e.target.closest(".pill");
  if (!btn) return;

  selectedCategory = btn.dataset.category;
  categoryFilters.querySelectorAll(".pill").forEach((p) => p.classList.remove("active"));
  btn.classList.add("active");
  renderCatalog();
});

productGrid.addEventListener("click", async (e) => {
  const posterTrigger = e.target.closest("[data-open-poster]");
  if (posterTrigger) {
    openPosterForProduct(posterTrigger.dataset.openPoster);
    return;
  }

  const btn = e.target.closest("button[data-action]");
  if (!btn) return;

  const { action, key } = btn.dataset;
  if (action === "inc") {
    cardQuantities[key] = (cardQuantities[key] || 1) + 1;
    const qtySpan = document.getElementById(`card-qty-${key}`);
    if (qtySpan) qtySpan.textContent = cardQuantities[key];
  } else if (action === "dec") {
    cardQuantities[key] = Math.max(1, (cardQuantities[key] || 1) - 1);
    const qtySpan = document.getElementById(`card-qty-${key}`);
    if (qtySpan) qtySpan.textContent = cardQuantities[key];
  } else if (action === "add") {
    if (!currentUser) {
      openModal(authModal);
      authFeedback.innerHTML = `<span style="color: var(--accent);">Please sign in first to add items to your synced bag.</span>`;
      return;
    }
    const qtyToAdd = cardQuantities[key] || 1;
    await updateCartItemDelta(key, qtyToAdd);
    cardQuantities[key] = 1;
    const qtySpan = document.getElementById(`card-qty-${key}`);
    if (qtySpan) qtySpan.textContent = "1";
  }
});

function parseUserCartSnapshot(userVal) {
  const rawCart = userVal?.cart || {};
  const normalizedItems = {};
  let computedTotal = 0;

  for (const product of CATALOG) {
    const entry = rawCart[product.key];
    let count = 0;
    let unitPrice = product.defaultPrice;

    if (typeof entry === "number") {
      count = entry;
    } else if (entry && typeof entry === "object") {
      count = Number(entry.count) || 0;
      if (Number(entry.unitPrice) > 0) {
        unitPrice = Number(entry.unitPrice);
      }
    }

    normalizedItems[product.key] = {
      key: product.key,
      name: product.name,
      count,
      unitPrice
    };

    computedTotal += count * unitPrice;
  }

  computedTotal = Math.round(computedTotal * 100) / 100;
  return {
    items: normalizedItems,
    totalCartAmount: computedTotal
  };
}

async function updateCartItemDelta(itemKey, delta) {
  if (!currentUser) return;

  const product = CATALOG.find((p) => p.key === itemKey);
  if (!product) return;

  const userRef = ref(db, `users/${currentUser.uid}`);
  const snap = await get(userRef);
  const currentData = snap.exists() ? snap.val() : {};
  const parsed = parseUserCartSnapshot(currentData);

  const existing = parsed.items[itemKey];
  const nextCount = Math.max(0, (existing?.count || 0) + delta);
  const unitPrice = existing?.unitPrice || product.defaultPrice;

  let newTotal = 0;
  for (const item of CATALOG) {
    const countForItem = item.key === itemKey ? nextCount : (parsed.items[item.key]?.count || 0);
    const priceForItem = item.key === itemKey ? unitPrice : (parsed.items[item.key]?.unitPrice || item.defaultPrice);
    newTotal += countForItem * priceForItem;
  }
  newTotal = Math.round(newTotal * 100) / 100;

  const updates = {
    email: currentUser.email || "",
    [`cart/${itemKey}/name`]: product.name,
    [`cart/${itemKey}/count`]: nextCount,
    [`cart/${itemKey}/unitPrice`]: unitPrice,
    totalCartAmount: newTotal,
    lastUpdatedFrom: "web"
  };

  await update(userRef, updates);

  if (delta > 0) {
    showToast(`Added ${delta} × ${product.name} to your synced TANGS bag.`);
  }
}

function renderCartDrawer() {
  if (!currentUser) {
    cartBadge.textContent = "0";
    cartTotalDisplay.textContent = "S$0.00";
    clearCartBtn.disabled = true;
    checkoutBtn.disabled = true;
    cartItemsContainer.innerHTML = `
      <p style="color: var(--muted); margin-bottom: 14px;">
        Sign in with your TANGS account to view items added in the Unity AR app or on the web.
      </p>
      <button type="button" id="drawerLoginPrompt" class="btn btn-primary">Sign In to Sync Bag</button>
    `;
    document.getElementById("drawerLoginPrompt")?.addEventListener("click", () => {
      closeOverlays();
      openModal(authModal);
    });
    return;
  }

  const activeItems = CATALOG
    .map((p) => liveCartState.items[p.key])
    .filter((entry) => entry && entry.count > 0);

  const totalUnits = activeItems.reduce((sum, item) => sum + item.count, 0);
  cartBadge.textContent = String(totalUnits);
  cartTotalDisplay.textContent = `S$${liveCartState.totalCartAmount.toFixed(2)}`;

  const hasItems = activeItems.length > 0;
  clearCartBtn.disabled = !hasItems;
  checkoutBtn.disabled = !hasItems;

  if (!hasItems) {
    cartItemsContainer.innerHTML = `
      <p style="color: var(--muted);">
        Your TANGS bag is currently empty. Scan a poster in the AR app or add an item from the catalog.
      </p>
    `;
    return;
  }

  cartItemsContainer.innerHTML = activeItems.map((item) => {
    const lineTotal = (item.count * item.unitPrice).toFixed(2);
    return `
      <div class="cart-item">
        <div class="cart-item-info">
          <h4>${item.name}</h4>
          <p>S$${item.unitPrice.toFixed(2)} each &bull; Subtotal: <strong>S$${lineTotal}</strong></p>
          <button type="button" class="remove-link" data-cart-action="remove" data-key="${item.key}">Remove</button>
        </div>
        <div class="cart-item-actions">
          <div class="qty-stepper">
            <button type="button" data-cart-action="dec" data-key="${item.key}">−</button>
            <span>${item.count}</span>
            <button type="button" data-cart-action="inc" data-key="${item.key}">+</button>
          </div>
        </div>
      </div>
    `;
  }).join("");
}

cartItemsContainer.addEventListener("click", async (e) => {
  const btn = e.target.closest("button[data-cart-action]");
  if (!btn || !currentUser) return;

  const { cartAction, key } = btn.dataset;
  const currentCount = liveCartState.items[key]?.count || 0;

  if (cartAction === "inc") {
    await updateCartItemDelta(key, 1);
  } else if (cartAction === "dec") {
    await updateCartItemDelta(key, -1);
  } else if (cartAction === "remove") {
    await updateCartItemDelta(key, -currentCount);
    showToast("Item removed from bag.");
  }
});

clearCartBtn.addEventListener("click", async () => {
  if (!currentUser) return;
  await resetCartInDatabase();
  showToast("Shopping bag cleared.");
});

checkoutBtn.addEventListener("click", async () => {
  if (!currentUser) return;

  const purchasedItems = CATALOG
    .map((p) => liveCartState.items[p.key])
    .filter((entry) => entry && entry.count > 0);

  if (purchasedItems.length === 0) return;

  const totalPaid = liveCartState.totalCartAmount;
  const orderPayload = {
    email: currentUser.email || "",
    totalPaid,
    createdAt: new Date().toISOString(),
    items: purchasedItems.map((i) => ({
      name: i.name,
      count: i.count,
      unitPrice: i.unitPrice,
      lineTotal: Math.round(i.count * i.unitPrice * 100) / 100
    }))
  };

  await push(ref(db, `users/${currentUser.uid}/orders`), orderPayload);
  await resetCartInDatabase();

  receiptDetails.innerHTML = purchasedItems.map((i) => `
    <div>
      <span>${i.name} × ${i.count}</span>
      <span>S$${(i.count * i.unitPrice).toFixed(2)}</span>
    </div>
  `).join("") + `
    <div style="border-top: 1px solid var(--border); margin-top: 8px; padding-top: 8px; font-weight: 700;">
      <span>Total Paid</span>
      <span>S$${totalPaid.toFixed(2)}</span>
    </div>
  `;

  closeOverlays();
  openModal(receiptModal);
});

async function resetCartInDatabase() {
  if (!currentUser) return;

  const updates = {
    email: currentUser.email || "",
    totalCartAmount: 0
  };

  for (const product of CATALOG) {
    const preservedPrice = liveCartState.items[product.key]?.unitPrice || product.defaultPrice;
    updates[`cart/${product.key}/name`] = product.name;
    updates[`cart/${product.key}/count`] = 0;
    updates[`cart/${product.key}/unitPrice`] = preservedPrice;
  }

  await update(ref(db, `users/${currentUser.uid}`), updates);
}

async function ensureUserNodeExists(user) {
  const userRef = ref(db, `users/${user.uid}`);
  const snap = await get(userRef);

  if (!snap.exists()) {
    const initialCart = {};
    for (const product of CATALOG) {
      initialCart[product.key] = {
        name: product.name,
        count: 0,
        unitPrice: product.defaultPrice
      };
    }

    await set(userRef, {
      email: user.email || "",
      totalCartAmount: 0,
      cart: initialCart
    });
  }
}

function startListeningToUserCart(uid) {
  if (unsubscribeUserListener) {
    unsubscribeUserListener();
    unsubscribeUserListener = null;
  }

  const userRef = ref(db, `users/${uid}`);
  unsubscribeUserListener = onValue(userRef, (snapshot) => {
    const val = snapshot.exists() ? snapshot.val() : {};
    liveCartState = parseUserCartSnapshot(val);
    renderCatalog();
    renderCartDrawer();
  });
}

loginSubmitBtn.addEventListener("click", async () => {
  const email = authEmail.value.trim();
  const password = authPassword.value;

  if (!email || !password) {
    authFeedback.innerHTML = `<span style="color: var(--danger);">Please enter both email and password.</span>`;
    return;
  }

  try {
    await signInWithEmailAndPassword(auth, email, password);
    authFeedback.textContent = "";
    closeOverlays();
    showToast("Signed in! Synced with your TANGS account.");
  } catch (err) {
    authFeedback.innerHTML = `<span style="color: var(--danger);">${err.message}</span>`;
  }
});

signupSubmitBtn.addEventListener("click", async () => {
  const email = authEmail.value.trim();
  const password = authPassword.value;

  if (!email || password.length < 6) {
    authFeedback.innerHTML = `<span style="color: var(--danger);">Enter a valid email and a password of at least 6 characters.</span>`;
    return;
  }

  try {
    const cred = await createUserWithEmailAndPassword(auth, email, password);
    await ensureUserNodeExists(cred.user);
    authFeedback.textContent = "";
    closeOverlays();
    showToast("Account created! You can now sign in with this account in Unity too.");
  } catch (err) {
    authFeedback.innerHTML = `<span style="color: var(--danger);">${err.message}</span>`;
  }
});

logoutBtn.addEventListener("click", async () => {
  await signOut(auth);
  closeOverlays();
  showToast("Logged out.");
});

onAuthStateChanged(auth, async (user) => {
  currentUser = user;

  if (user) {
    authDot.classList.add("online");
    userStatusText.textContent = user.email;
    openAuthBtn.style.display = "none";
    logoutBtn.style.display = "inline-block";
    syncCardCopy.textContent = `Signed in as ${user.email}. Any items added in your Unity AR session appear automatically in your bag.`;
    syncStatusTag.textContent = `Live Sync Active • UID: ${user.uid.slice(0, 8)}…`;

    await ensureUserNodeExists(user);
    startListeningToUserCart(user.uid);
  } else {
    if (unsubscribeUserListener) {
      unsubscribeUserListener();
      unsubscribeUserListener = null;
    }

    liveCartState = { items: {}, totalCartAmount: 0 };
    authDot.classList.remove("online");
    userStatusText.textContent = "Guest (Sign in to sync AR cart)";
    openAuthBtn.style.display = "inline-block";
    logoutBtn.style.display = "none";
    syncCardCopy.textContent = "Sign in using the same email and password from the Unity AR app to load your saved cart automatically.";
    syncStatusTag.textContent = "Status: Waiting for sign-in";

    renderCatalog();
    renderCartDrawer();
  }
});

function openModal(modalEl) {
  backdrop.classList.add("open");
  modalEl.classList.add("open");
}

function openCartDrawer() {
  backdrop.classList.add("open");
  cartDrawer.classList.add("open");
}

function closeOverlays() {
  backdrop.classList.remove("open");
  authModal.classList.remove("open");
  posterModal.classList.remove("open");
  receiptModal.classList.remove("open");
  cartDrawer.classList.remove("open");
}

openAuthBtn.addEventListener("click", () => {
  authFeedback.textContent = "";
  openModal(authModal);
});
closeAuthBtn.addEventListener("click", closeOverlays);
closePosterBtn.addEventListener("click", closeOverlays);
openCartBtn.addEventListener("click", openCartDrawer);
closeCartBtn.addEventListener("click", closeOverlays);
closeReceiptBtn.addEventListener("click", closeOverlays);
doneReceiptBtn.addEventListener("click", closeOverlays);
backdrop.addEventListener("click", closeOverlays);

let toastTimer = null;
function showToast(message) {
  toastEl.textContent = message;
  toastEl.classList.add("show");
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => toastEl.classList.remove("show"), 2800);
}

renderCatalog();
renderCartDrawer();