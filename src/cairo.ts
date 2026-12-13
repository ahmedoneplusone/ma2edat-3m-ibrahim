import { traffic } from './neighborhood'

// Keep the road just above the counter. Only the scenery stretches to fit.
export function cairo(zone: number) {
  return `<svg viewBox="0 0 1500 450" preserveAspectRatio="none" aria-hidden="true">
    <image href="/art/lane${zone}.webp" width="1500" height="388" preserveAspectRatio="none"/>
    <rect y="387" width="1500" height="63" fill="#724748"/>
    <g opacity=".92">
      <animateTransform attributeName="transform" type="translate"
        values="1750 351;-80 351;-80 351" keyTimes="0;.52;1" dur="16s" repeatCount="indefinite"/>
      <ellipse rx="103" ry="6" fill="#502640" opacity=".4"/>
      <image href="/art/microbus.webp" transform="scale(-1 1)" x="-107" y="-111" width="214" height="112"/>
    </g>
    ${traffic()}
  </svg>`
}
