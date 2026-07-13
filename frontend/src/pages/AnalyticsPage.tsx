import { Box, Card, CardContent, Paper, Stack, Typography } from '@mui/material';
import { LineChart } from '@mui/x-charts/LineChart';
import { BarChart } from '@mui/x-charts/BarChart';
import { useCycleTime, useThroughput, useWorkload } from '../hooks/queries';
import { QueryState } from '../components/QueryState';
import type { CycleTimeResponse, ThroughputResponse, WorkloadResponse } from '../api/types';

const CHART_HEIGHT = 300;

function Section({ title, subtitle, children }: { title: string; subtitle?: string; children: React.ReactNode }) {
  return (
    <Paper variant="outlined" sx={{ p: 2 }}>
      <Typography variant="h6">{title}</Typography>
      {subtitle && (
        <Typography variant="body2" color="text.secondary" sx={{ mb: 1 }}>
          {subtitle}
        </Typography>
      )}
      {children}
    </Paper>
  );
}

function StatCard({ label, value }: { label: string; value: string }) {
  return (
    <Card variant="outlined" sx={{ minWidth: 160, flex: 1 }}>
      <CardContent>
        <Typography variant="h4" sx={{ fontWeight: 700 }}>
          {value}
        </Typography>
        <Typography variant="body2" color="text.secondary">
          {label}
        </Typography>
      </CardContent>
    </Card>
  );
}

const EMPTY_HINT = 'No analytics yet. Run the ETL: `python etl/seed_data.py` then `python etl/pipeline.py`.';

function ThroughputSection() {
  const query = useThroughput(30);
  return (
    <Section title="Throughput" subtitle="Tasks created vs. completed per day (last 30 days)">
      <QueryState query={query} isEmpty={(d: ThroughputResponse) => d.points.length === 0} emptyMessage={EMPTY_HINT}>
        {(data) => (
          <Box sx={{ width: '100%' }}>
            <LineChart
              height={CHART_HEIGHT}
              xAxis={[{ data: data.points.map((p) => p.date), scaleType: 'point' }]}
              series={[
                { data: data.points.map((p) => p.tasksCreated), label: 'Created', color: '#2563eb' },
                { data: data.points.map((p) => p.tasksCompleted), label: 'Completed', color: '#16a34a' },
              ]}
            />
          </Box>
        )}
      </QueryState>
    </Section>
  );
}

function CycleTimeSection() {
  const query = useCycleTime();
  return (
    <Section title="Cycle time" subtitle="How long tasks take from creation to completion">
      <QueryState query={query} isEmpty={(d: CycleTimeResponse) => d.completedCount === 0} emptyMessage={EMPTY_HINT}>
        {(data) => (
          <Stack spacing={2}>
            <Stack direction="row" spacing={2} useFlexGap sx={{ flexWrap: 'wrap' }}>
              <StatCard
                label="Avg cycle time"
                value={data.overallAverageCycleHours != null ? `${data.overallAverageCycleHours} h` : '—'}
              />
              <StatCard label="Completed tasks" value={String(data.completedCount)} />
              <StatCard label="Reopened" value={String(data.reopenedCount)} />
            </Stack>
            {data.byProject.length > 0 && (
              <Box sx={{ width: '100%' }}>
                <BarChart
                  height={CHART_HEIGHT}
                  xAxis={[{ data: data.byProject.map((p) => p.projectName), scaleType: 'band' }]}
                  series={[{ data: data.byProject.map((p) => p.averageCycleHours), label: 'Avg cycle (hours)', color: '#7c3aed' }]}
                />
              </Box>
            )}
          </Stack>
        )}
      </QueryState>
    </Section>
  );
}

function WorkloadSection() {
  const query = useWorkload();
  return (
    <Section title="Workload" subtitle="Open vs. completed tasks per assignee (current snapshot)">
      <QueryState query={query} isEmpty={(d: WorkloadResponse) => d.users.length === 0} emptyMessage={EMPTY_HINT}>
        {(data) => (
          <Box sx={{ width: '100%' }}>
            <BarChart
              height={CHART_HEIGHT}
              xAxis={[{ data: data.users.map((u) => u.userName), scaleType: 'band' }]}
              series={[
                { data: data.users.map((u) => u.openTasks), label: 'Open', color: '#f59e0b' },
                { data: data.users.map((u) => u.completedTasks), label: 'Completed', color: '#16a34a' },
              ]}
            />
          </Box>
        )}
      </QueryState>
    </Section>
  );
}

export function AnalyticsPage() {
  // The "data as of" timestamp comes from the ETL run; surface it so managers know the data isn't live.
  const throughput = useThroughput(30);
  const asOf = throughput.data?.asOf ?? null;

  return (
    <Box>
      <Box sx={{ display: 'flex', alignItems: 'baseline', gap: 2, mb: 3, flexWrap: 'wrap' }}>
        <Typography variant="h4" sx={{ fontWeight: 700 }}>
          Analytics
        </Typography>
        <Typography variant="body2" color="text.secondary">
          {asOf ? `Data as of ${asOf} UTC` : 'Data as of — (ETL not run yet)'}
        </Typography>
      </Box>

      <Stack spacing={3}>
        <ThroughputSection />
        <CycleTimeSection />
        <WorkloadSection />
      </Stack>
    </Box>
  );
}
