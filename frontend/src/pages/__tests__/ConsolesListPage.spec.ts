import { flushPromises, mount } from '@vue/test-utils'
import { createMemoryHistory, createRouter, RouterLink, RouterView } from 'vue-router'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '@/api/http'
import type { ConsoleDto, ConsoleListQuery, ManufacturerDto } from '@/types/api'
import { useNotice } from '@/composables/useNotice'
import ConsolesListPage from '../ConsolesListPage.vue'

const { getConsolesMock, deleteConsoleMock, getManufacturersMock } = vi.hoisted(() => ({
  getConsolesMock: vi.fn<(query: ConsoleListQuery) => Promise<ConsoleDto[]>>(),
  deleteConsoleMock: vi.fn<(id: number) => Promise<void>>(),
  getManufacturersMock: vi.fn<() => Promise<ManufacturerDto[]>>(),
}))

vi.mock('@/api/consoles', () => ({
  getConsoles: getConsolesMock,
  deleteConsole: deleteConsoleMock,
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
    deleteConsoleMock.mockReset().mockResolvedValue()
    useNotice().clearNotice()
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

  it('removes a deleted console and confirms it in the notice', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true)
    const wrapper = await mountAt('/consoles')

    await wrapper.get('button.danger').trigger('click')
    await flushPromises()

    expect(deleteConsoleMock).toHaveBeenCalledWith(1)
    expect(wrapper.find('table').exists()).toBe(false)
    expect(useNotice().notice.value).toBe('Deleted NES.')
  })

  it('links each manufacturer to this list filtered by it, keeping the search and sort', async () => {
    const wrapper = await mountAt('/consoles?search=n&sort=releaseYear')

    const link = wrapper.get('tbody').findComponent(RouterLink)

    expect(link.props('to')).toEqual({
      query: { search: 'n', sort: 'releaseYear', manufacturerId: '1' },
    })
  })
})
