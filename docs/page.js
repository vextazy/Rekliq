function fillSlots() {
  for (const slot of document.querySelectorAll(".slot")) {
    const isVideo = slot.dataset.kind === "video";
    const media = document.createElement(isVideo ? "video" : "img");
    media.className = "media";
    if (isVideo) {
      const still = matchMedia("(prefers-reduced-motion: reduce)").matches;
      media.muted = true;
      media.loop = true;
      media.playsInline = true;
      media.preload = "auto";
      media.autoplay = !still;
      media.controls = still;
      media.setAttribute("aria-label", slot.dataset.alt);
      if (!still) media.addEventListener("click", () => media.paused ? media.play() : media.pause());
    } else {
      media.alt = slot.dataset.alt;
    }
    media.addEventListener(isVideo ? "loadedmetadata" : "load", () => slot.replaceWith(media), { once: true });
    media.src = slot.dataset.src;
  }
}

async function findRelease() {
  if (!location.hostname.endsWith("github.io")) return;
  try {
    const answer = await fetch("https://api.github.com/repos/vextazy/Rekliq/releases/latest");
    if (!answer.ok) return;
    const release = await answer.json();
    const file = release.assets.find(asset => asset.name === "Rekliq-setup.exe");
    if (!file) return;
    const version = release.tag_name.replace(/^v/, "");
    document.querySelector("[data-release]").textContent = `Version ${version}, Windows 10 and 11, ${Math.round(file.size / 1e6)} MB`;
  } catch {
    return;
  }
}

fillSlots();
findRelease();
