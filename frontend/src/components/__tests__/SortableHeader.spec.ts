import { describe, expect, it } from 'vitest'
import { mount } from '@vue/test-utils'
import SortableHeader from '../SortableHeader.vue'

function mountHeader(sort: string, dir: 'asc' | 'desc' = 'asc') {
  return mount(SortableHeader, {
    props: { column: 'releaseYear', label: 'Released', sort, dir },
    attachTo: document.createElement('tr'),
  })
}

describe('SortableHeader', () => {
  it('marks the active column with aria-sort and an arrow', () => {
    const wrapper = mountHeader('releaseYear', 'desc')

    expect(wrapper.find('th').attributes('aria-sort')).toBe('descending')
    expect(wrapper.text()).toBe('Released ▼')
  })

  it('leaves other columns unmarked', () => {
    const wrapper = mountHeader('name')

    expect(wrapper.find('th').attributes('aria-sort')).toBeUndefined()
    expect(wrapper.text()).toBe('Released')
  })

  it('emits its column when clicked', async () => {
    const wrapper = mountHeader('name')

    await wrapper.find('button').trigger('click')

    expect(wrapper.emitted('sort')).toEqual([['releaseYear']])
  })
})
