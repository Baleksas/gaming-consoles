import { describe, expect, it, vi } from 'vitest'
import type { MapManufacturerDto } from '@/types/api'
import { createPopupContent } from '../mapPopup'

function manufacturer(overrides: Partial<MapManufacturerDto> = {}): MapManufacturerDto {
  return {
    id: 2,
    name: 'Sega',
    country: 'Japan',
    headquartersCity: 'Tokyo',
    foundedYear: 1960,
    latitude: 35.65,
    longitude: 139.74,
    consoleCount: 2,
    ...overrides,
  }
}

describe('createPopupContent', () => {
  it('shows name, location, founded year and a link to the filtered console list', () => {
    const content = createPopupContent(manufacturer(), () => {})

    expect(content.querySelector('strong')?.textContent).toBe('Sega')
    expect(content.textContent).toContain('Tokyo, Japan · founded 1960')
    const link = content.querySelector('a')
    expect(link?.textContent).toBe('2 consoles')
    expect(link?.getAttribute('href')).toBe('/consoles?manufacturerId=2')
  })

  it('uses the singular for one console and no link for none', () => {
    expect(
      createPopupContent(manufacturer({ consoleCount: 1 }), () => {}).querySelector('a')
        ?.textContent,
    ).toBe('1 console')

    const none = createPopupContent(manufacturer({ consoleCount: 0 }), () => {})
    expect(none.querySelector('a')).toBeNull()
    expect(none.textContent).toContain('No consoles')
  })

  it('routes in-app instead of following the link', () => {
    const onNavigate = vi.fn<(path: string) => void>()
    const link = createPopupContent(manufacturer(), onNavigate).querySelector('a')!

    const event = new MouseEvent('click', { cancelable: true })
    link.dispatchEvent(event)

    expect(event.defaultPrevented).toBe(true)
    expect(onNavigate).toHaveBeenCalledWith('/consoles?manufacturerId=2')
  })

  it('renders names as text, not markup', () => {
    const content = createPopupContent(
      manufacturer({ name: '<img src=x onerror=alert(1)>' }),
      () => {},
    )

    expect(content.querySelector('img')).toBeNull()
    expect(content.querySelector('strong')?.textContent).toBe('<img src=x onerror=alert(1)>')
  })
})
