import type { MapManufacturerDto } from '@/types/api'
import { request } from './http'

export function getMapManufacturers(): Promise<MapManufacturerDto[]> {
  return request<MapManufacturerDto[]>('/map/manufacturers')
}
