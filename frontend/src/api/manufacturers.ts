import type { ListQuery, ManufacturerDto, ManufacturerRequest } from '@/types/api'
import { request } from './http'

export const manufacturerFields = [
  'name',
  'country',
  'headquartersCity',
  'foundedYear',
  'latitude',
  'longitude',
] as const satisfies readonly (keyof ManufacturerRequest)[]

export function getManufacturers(query: ListQuery = {}): Promise<ManufacturerDto[]> {
  return request<ManufacturerDto[]>('/manufacturers', { query: { ...query } })
}

export function getManufacturer(id: number): Promise<ManufacturerDto> {
  return request<ManufacturerDto>(`/manufacturers/${id}`)
}

export function createManufacturer(body: ManufacturerRequest): Promise<ManufacturerDto> {
  return request<ManufacturerDto>('/manufacturers', { method: 'POST', body })
}

export function updateManufacturer(id: number, body: ManufacturerRequest): Promise<void> {
  return request<void>(`/manufacturers/${id}`, { method: 'PUT', body })
}

export function deleteManufacturer(id: number): Promise<void> {
  return request<void>(`/manufacturers/${id}`, { method: 'DELETE' })
}
