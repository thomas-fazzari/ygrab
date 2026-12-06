const mark = (modality: string) => () => {
  document.documentElement.dataset.modality = modality;
};

/**
 * Marks `<html>` with `data-modality`, so a focus that Kobalte moves after a click shows no ring.
 *
 * @remarks Kobalte cancels the focus of a click, so Chrome draws its later focus as a keyboard one.
 */
export function trackModality() {
  document.addEventListener("pointerdown", mark("pointer"), { capture: true });
  document.addEventListener("keydown", mark("keyboard"), { capture: true });
}
