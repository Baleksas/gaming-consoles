import type { MapManufacturerDto } from '@/types/api'

// Built from DOM nodes with textContent (not an HTML string) so data can't inject markup.
// The consoles link calls onNavigate so the app can route without a full page reload.
export function createPopupContent(
  manufacturer: MapManufacturerDto,
  onNavigate: (path: string) => void,
): HTMLElement {
  const root = document.createElement('div')

  const name = document.createElement('strong')
  name.textContent = manufacturer.name

  const details = document.createElement('div')
  details.textContent = `${manufacturer.headquartersCity}, ${manufacturer.country} · founded ${manufacturer.foundedYear}`

  const consoles = document.createElement('div')
  const count = manufacturer.consoleCount
  if (count === 0) {
    consoles.textContent = 'No consoles'
  } else {
    const path = `/consoles?manufacturerId=${manufacturer.id}`
    const link = document.createElement('a')
    link.href = path
    link.textContent = count === 1 ? '1 console' : `${count} consoles`
    link.addEventListener('click', (event) => {
      event.preventDefault()
      onNavigate(path)
    })
    consoles.append(link)
  }

  root.append(name, details, consoles)
  return root
}
