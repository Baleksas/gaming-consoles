import { flushPromises, mount } from '@vue/test-utils'
import { createMemoryHistory, createRouter, RouterView } from 'vue-router'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import type { ManufacturerDto, ManufacturerRequest } from '@/types/api'
import ManufacturerEditPage from '../ManufacturerEditPage.vue'

const { getManufacturerMock } = vi.hoisted(() => ({
  getManufacturerMock: vi.fn<(id: number) => Promise<ManufacturerDto>>(),
}))

vi.mock('@/api/manufacturers', () => ({
  createManufacturer: vi.fn<(body: ManufacturerRequest) => Promise<ManufacturerDto>>(),
  getManufacturer: getManufacturerMock,
  manufacturerFields: [
    'name',
    'country',
    'headquartersCity',
    'foundedYear',
    'latitude',
    'longitude',
  ],
  updateManufacturer: vi.fn<(id: number, body: ManufacturerRequest) => Promise<void>>(),
}))

function manufacturer(id: number): ManufacturerDto {
  return {
    id,
    name: `Manufacturer ${id}`,
    country: 'Japan',
    headquartersCity: 'Kyoto',
    foundedYear: 1889,
    latitude: 34.9697,
    longitude: 135.7556,
  }
}

function createTestRouter() {
  return createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/manufacturers/new', component: ManufacturerEditPage },
      {
        path: '/manufacturers/:id(\\d+)/edit',
        component: ManufacturerEditPage,
        props: (route) => ({ id: Number(route.params.id) }),
      },
    ],
  })
}

describe('ManufacturerEditPage', () => {
  beforeEach(() => {
    getManufacturerMock.mockReset()
  })

  it('reloads the form for a changed id and ignores an older pending response', async () => {
    let resolveFirst: (value: ManufacturerDto) => void = () => {}
    getManufacturerMock.mockImplementation((id: number) =>
      id === 1
        ? new Promise<ManufacturerDto>((resolve) => {
            resolveFirst = resolve
          })
        : Promise.resolve(manufacturer(id)),
    )

    const router = createTestRouter()
    await router.push('/manufacturers/1/edit')
    await router.isReady()
    const wrapper = mount(RouterView, { global: { plugins: [router] } })

    await router.push('/manufacturers/2/edit')
    await flushPromises()

    expect(wrapper.get<HTMLInputElement>('#name').element.value).toBe('Manufacturer 2')

    resolveFirst(manufacturer(1))
    await flushPromises()

    expect(wrapper.get<HTMLInputElement>('#name').element.value).toBe('Manufacturer 2')
    expect(getManufacturerMock).toHaveBeenNthCalledWith(1, 1)
    expect(getManufacturerMock).toHaveBeenNthCalledWith(2, 2)
  })

  it('shows an empty form when navigating from an edit to a new manufacturer', async () => {
    getManufacturerMock.mockImplementation((id: number) => Promise.resolve(manufacturer(id)))

    const router = createTestRouter()
    await router.push('/manufacturers/1/edit')
    await router.isReady()
    const wrapper = mount(RouterView, { global: { plugins: [router] } })
    await flushPromises()
    expect(wrapper.get<HTMLInputElement>('#name').element.value).toBe('Manufacturer 1')

    await router.push('/manufacturers/new')
    await flushPromises()

    expect(wrapper.get<HTMLInputElement>('#name').element.value).toBe('')
    expect(wrapper.get<HTMLInputElement>('#foundedYear').element.value).toBe('')
  })
})
