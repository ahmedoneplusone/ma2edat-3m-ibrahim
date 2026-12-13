// Assemble the plain sandwich from the same patties and open bread as the cart.
// A single sprite is shared by the ticket, plate, handoff and bite animation.
export let falafelURL = '/art/loaf.webp'
async function assemble() {
  const [pita, pan] = await Promise.all(
    ['loaf', 'falafelone'].map(async (name) => {
      const art = new Image()
      art.src = '/art/' + name + '.webp'
      await art.decode()
      return art
    }),
  )
  const canvas = document.createElement('canvas')
  canvas.width = 408
  canvas.height = 272
  const c = canvas.getContext('2d')!
  c.drawImage(pita, 0, 0)
  c.clip(new Path2D('M24 216 Q30 96 240 44 Q332 23 382 78 Q367 146 287 184 Q178 230 24 216Z'))
  for (const [x, y, r, tilt] of [
    [304, 98, 63, -0.12],
    [110, 167, 69, -0.22],
    [209, 137, 73, -0.26],
  ]) {
    c.save()
    c.translate(x, y)
    c.rotate(tilt)
    c.shadowColor = '#461904'
    c.shadowBlur = 12
    c.shadowOffsetY = 8
    c.beginPath()
    c.ellipse(0, 0, r, r * 0.88, 0, 0, Math.PI * 2)
    c.fillStyle = '#74300c'
    c.fill()
    c.clip()
    c.shadowColor = 'transparent'
    c.drawImage(pan, 66, 157, 114, 100, -r, -r * 0.88, r * 2, r * 1.76)
    c.restore()
  }
  canvas.toBlob((blob) => {
    if (!blob) return
    falafelURL = URL.createObjectURL(blob)
    document
      .querySelectorAll<HTMLImageElement>('img.plainFalafel')
      .forEach((img) => (img.src = falafelURL))
  })
}
void assemble().catch((e) => console.warn('Sandwich unavailable', e))
