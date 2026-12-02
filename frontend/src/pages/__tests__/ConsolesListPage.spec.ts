import { flushPromises, mount } from '@vue/test-utils'
import { createMemoryHistory, createRouter, RouterView } from 'vue-router'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '@/api/http'
import type { ConsoleDto, ConsoleListQuery, ManufacturerDto } from '@/types/api'
import ConsolesListPage from '../ConsolesListPage.vue'

const { getConsolesMock, getManufacturersMock } = vi.hoisted(() => ({
  getConsolesMock: vi.fn<(query: ConsoleListQuery) => Promise<ConsoleDto[]>>(),
  getManufacturersMock: vi.fn<() => Promise<ManufacturerDto[]>>(),
}))

vi.mock('@/api/consoles', () => ({
  getConsoles: getConsolesMock,
  deleteConsole: vi.fn<(id: number) => Promise<void>>(),
}))
vi.mock('@/api/manufacturers', () => ({ getManufacturers: getManufacturersMock }))

const nes: ConsoleDto = {
  id: 1,
  name: 'NES',
  manufacturerId: 1,
  manufacturerName: 'Nintendo',
  releaseYear: 1983,
  unitsSold: 61910000,
}

async function mountAt(url: string) {
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [{ path: '/consoles', component: ConsolesListPage }],
  })
  await router.push(url)
  await router.isReady()
  const wrapper = mount(RouterView, { global: { plugins: [router], stubs: { RouterLink: true } } })
  await flushPromises()
  return wrapper
}

describe('ConsolesListPage', () => {
  beforeEach(() => {
    getConsolesMock.mockReset().mockResolvedValue([nes])
    getManufacturersMock.mockReset().mockResolvedValue([])
  })

  it('sends an invalid manufacturerId to the API and shows its 400 instead of an unfiltered list', async () => {
    getConsolesMock.mockRejectedValue(
      new ApiError(400, { errors: { manufacturerId: ["The value 'abc' is not valid."] } }),
    )

    const wrapper = await mountAt('/consoles?manufacturerId=abc')

    expect(getConsolesMock).toHaveBeenCalledWith(expect.objectContaining({ manufacturerId: 'abc' }))
    expect(wrapper.get('[role="alert"]').text()).toBe(
      "Could not load consoles: The value 'abc' is not valid.",
    )
    expect(wrapper.find('table').exists()).toBe(false)
  })

  it('still lists consoles but marks the filter unavailable when manufacturers fail to load', async () => {
    getManufacturersMock.mockRejectedValue(new TypeError('Failed to fetch'))

    const wrapper = await mountAt('/consoles')

    expect(wrapper.find('tbody').text()).toContain('NES')
    expect(wrapper.get('#manufacturerFilter-error').text()).toContain('Filter unavailable')
    expect(wrapper.get('#manufacturerFilter').attributes('aria-describedby')).toBe(
      'manufacturerFilter-error',
    )
  })
})
