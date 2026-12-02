<script setup lang="ts">
import { onBeforeUnmount, onMounted, useTemplateRef, watch } from 'vue'
import L from 'leaflet'
import 'leaflet/dist/leaflet.css'
// Leaflet's default icon paths break under Vite's bundling, so the images are imported.
import markerIcon from 'leaflet/dist/images/marker-icon.png'
import markerIcon2x from 'leaflet/dist/images/marker-icon-2x.png'
import markerShadow from 'leaflet/dist/images/marker-shadow.png'
import { createPopupContent } from './mapPopup'
import type { MapManufacturerDto } from '@/types/api'

const props = defineProps<{ manufacturers: MapManufacturerDto[] }>()
const emit = defineEmits<{ navigate: [path: string] }>()

const icon = L.icon({
  iconUrl: markerIcon,
  iconRetinaUrl: markerIcon2x,
  shadowUrl: markerShadow,
  iconSize: [25, 41],
  iconAnchor: [12, 41],
  popupAnchor: [1, -34],
  shadowSize: [41, 41],
})

const container = useTemplateRef<HTMLDivElement>('container')
let map: L.Map | undefined
const markers = L.layerGroup()

function render(manufacturers: MapManufacturerDto[]) {
  if (!map) return
  markers.clearLayers()

  const points: L.LatLngTuple[] = manufacturers.map((m) => [m.latitude, m.longitude])
  manufacturers.forEach((m, i) => {
    L.marker(points[i]!, { icon, title: m.name })
      .bindPopup(() => createPopupContent(m, (path) => emit('navigate', path)))
      .addTo(markers)
  })

  // Cap the zoom so a single manufacturer doesn't zoom to street level.
  if (points.length > 0) map.fitBounds(points, { padding: [32, 32], maxZoom: 6 })
  else map.setView([20, 0], 2)
}

onMounted(() => {
  map = L.map(container.value!)
  L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19,
    attribution:
      '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  }).addTo(map)
  markers.addTo(map)
  render(props.manufacturers)
})

watch(() => props.manufacturers, render)

onBeforeUnmount(() => {
  map?.remove()
  map = undefined
})
</script>

<template>
  <div ref="container" class="map" role="region" aria-label="Manufacturer headquarters map" />
</template>
